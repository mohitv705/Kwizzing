using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using QuizApi.Data;
using QuizApi.DTOs;
using QuizApi.Models;

namespace QuizApi.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize] // Requires valid JWT Token for all endpoints
public class CategoriesController : ControllerBase
{
    private readonly AppDbContext _context;

    public CategoriesController(AppDbContext context)
    {
        _context = context;
    }

    // GET: api/Categories
    [HttpGet]
    [AllowAnonymous]
    public async Task<ActionResult<IEnumerable<CategoryDto>>> GetCategories()
    {
        var categories = await _context.Categories
            .AsNoTracking()
            .Select(c => new CategoryDto
            {
                Id = c.Id,
                Name = c.Name,
                Description = c.Description,
                QuizCount = c.Quizzes.Count // Dynamically maps quiz count
            })
            .ToListAsync();

        return Ok(categories);
    }

    // GET: api/Categories/5
    [HttpGet("{id}")]
    [AllowAnonymous]
    public async Task<ActionResult<CategoryDto>> GetCategory(int id)
    {
        var category = await _context.Categories
            .AsNoTracking()
            .Where(c => c.Id == id)
            .Select(c => new CategoryDto
            {
                Id = c.Id,
                Name = c.Name,
                Description = c.Description,
                QuizCount = c.Quizzes.Count
            })
            .FirstOrDefaultAsync();

        if (category == null)
        {
            return NotFound(new { message = "Category not found." });
        }

        return Ok(category);
    }

    // GET: api/Categories/5/quizzes (Browse quizzes within a category)
    [HttpGet("{id}/quizzes")]
    [AllowAnonymous]
    public async Task<ActionResult<PagedResult<QuizDto>>> GetQuizzesByCategory(
        int id,
        [FromQuery] string? search,
        [FromQuery] int pageNumber = 1,
        [FromQuery] int pageSize = 10)
    {
        var categoryExists = await _context.Categories.AnyAsync(c => c.Id == id);
        if (!categoryExists)
        {
            return NotFound(new { message = "Category not found." });
        }

        pageNumber = pageNumber < 1 ? 1 : pageNumber;
        pageSize = pageSize > 50 ? 50 : (pageSize < 1 ? 10 : pageSize);

        var query = _context.Quizzes.AsNoTracking().Where(q => q.CategoryId == id);

        if (!string.IsNullOrWhiteSpace(search))
        {
            var searchTerm = search.Trim().ToLower();
            query = query.Where(q => q.Title.ToLower().Contains(searchTerm) ||
                                     (q.Description != null && q.Description.ToLower().Contains(searchTerm)));
        }

        var totalCount = await query.CountAsync();

        var items = await query
            .OrderByDescending(q => q.Id)
            .Skip((pageNumber - 1) * pageSize)
            .Take(pageSize)
            .Select(q => new QuizDto
            {
                Id = q.Id,
                Title = q.Title,
                Description = q.Description,
                CategoryId = q.CategoryId,
                CategoryName = q.Category != null ? q.Category.Name : null,
                TimeLimitInMinutes = q.TimeLimitInMinutes ?? 0,
                PassingPercentage = q.PassingPercentage,
                QuestionsCount=q.Questions.Count
            })
            .ToListAsync();

        return Ok(new PagedResult<QuizDto>
        {
            Items = items,
            TotalCount = totalCount,
            PageNumber = pageNumber,
            PageSize = pageSize
        });
    }

    // POST: api/Categories (Restricted to Admin & Creator roles)
    [HttpPost]
    [Authorize(Roles = "Admin,Creator")]
    public async Task<ActionResult<CategoryDto>> CreateCategory([FromBody] CreateCategoryDto dto)
    {
        if (string.IsNullOrWhiteSpace(dto.Name))
        {
            return BadRequest(new { message = "Category name is required." });
        }

        // Duplicate name validation (case-insensitive)
        var exists = await _context.Categories
            .AnyAsync(c => c.Name.ToLower() == dto.Name.Trim().ToLower());

        if (exists)
        {
            return BadRequest(new { message = "A category with this name already exists." });
        }

        var category = new Category
        {
            Name = dto.Name.Trim(),
            Description = dto.Description?.Trim()
        };

        _context.Categories.Add(category);
        await _context.SaveChangesAsync();

        var result = new CategoryDto
        {
            Id = category.Id,
            Name = category.Name,
            Description = category.Description,
            QuizCount = 0
        };

        return CreatedAtAction(nameof(GetCategory), new { id = category.Id }, result);
    }

    // PUT: api/Categories/5 (NEW: Restricted to Admin & Creator roles)
    [HttpPut("{id}")]
    [Authorize(Roles = "Admin,Creator")]
    public async Task<IActionResult> UpdateCategory(int id, [FromBody] CreateCategoryDto dto)
    {
        if (string.IsNullOrWhiteSpace(dto.Name))
        {
            return BadRequest(new { message = "Category name is required." });
        }

        var category = await _context.Categories.FindAsync(id);
        if (category == null)
        {
            return NotFound(new { message = "Category not found." });
        }

        // Prevent duplicate names when updating
        var duplicateExists = await _context.Categories
            .AnyAsync(c => c.Id != id && c.Name.ToLower() == dto.Name.Trim().ToLower());

        if (duplicateExists)
        {
            return BadRequest(new { message = "Another category with this name already exists." });
        }

        category.Name = dto.Name.Trim();
        category.Description = dto.Description?.Trim();

        await _context.SaveChangesAsync();

        return NoContent();
    }

    // DELETE: api/Categories/5 (NEW: Restricted to Admin role only)
    [HttpDelete("{id}")]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> DeleteCategory(int id)
    {
        var category = await _context.Categories
            .Include(c => c.Quizzes)
            .FirstOrDefaultAsync(c => c.Id == id);

        if (category == null)
        {
            return NotFound(new { message = "Category not found." });
        }

        // Deletion safety check
        if (category.Quizzes.Any())
        {
            return BadRequest(new
            {
                message = "Cannot delete this category because active quizzes are assigned to it. Delete or reassign those quizzes first."
            });
        }

        _context.Categories.Remove(category);
        await _context.SaveChangesAsync();

        return Ok(new { message = "Category deleted successfully." });
    }
}