using System.Linq;
using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using QuizApi.Data;
using QuizApi.DTOs;
using QuizApi.Models;

namespace QuizApi.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public class QuizzesController : ControllerBase
{
    private readonly AppDbContext _context;

    public QuizzesController(AppDbContext context)
    {
        _context = context;
    }

    // GET: api/Quizzes (Paginated, Searchable, & Sortable)
    [HttpGet]
    [AllowAnonymous]
    public async Task<ActionResult<PagedResult<QuizDto>>> GetQuizzes(
        [FromQuery] int? categoryId,
        [FromQuery] string? search,
        [FromQuery] string? sortBy = "date",
        [FromQuery] bool isDescending = true,
        [FromQuery] int pageNumber = 1,
        [FromQuery] int pageSize = 10)
    {
        pageNumber = pageNumber < 1 ? 1 : pageNumber;
        pageSize = pageSize > 50 ? 50 : (pageSize < 1 ? 10 : pageSize);

        var query = _context.Quizzes.AsNoTracking().AsQueryable();

        if (categoryId.HasValue)
        {
            query = query.Where(q => q.CategoryId == categoryId.Value);
        }

        if (!string.IsNullOrWhiteSpace(search))
        {
            var searchTerm = search.Trim().ToLower();
            query = query.Where(q => q.Title.ToLower().Contains(searchTerm) ||
                                     (q.Description != null && q.Description.ToLower().Contains(searchTerm)));
        }

        query = sortBy?.ToLower() switch
        {
            "title" => isDescending ? query.OrderByDescending(q => q.Title) : query.OrderBy(q => q.Title),
            "questions" => isDescending ? query.OrderByDescending(q => q.Questions.Count) : query.OrderBy(q => q.Questions.Count),
            _ => isDescending ? query.OrderByDescending(q => q.Id) : query.OrderBy(q => q.Id)
        };

        var totalCount = await query.CountAsync();

        var items = await query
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
                QuestionsCount= q.Questions.Count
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

    // GET: api/Quizzes/5
    [HttpGet("{id}")]
    [AllowAnonymous]
    public async Task<ActionResult<QuizDto>> GetQuiz(int id)
    {
        var quiz = await _context.Quizzes
            .Include(q => q.Questions)
            .ThenInclude(q => q.Options)
            .FirstOrDefaultAsync(q => q.Id == id);

        if (quiz == null)
            return NotFound(new { message = "Quiz not found." });

        var quizDto = new QuizDto
        {
            Id = quiz.Id,
            Title = quiz.Title,
            Description = quiz.Description,
            CategoryId = quiz.CategoryId,
            TimeLimitInMinutes = quiz.TimeLimitInMinutes ?? 0,
            PassingPercentage = quiz.PassingPercentage,
            Questions = quiz.Questions.Select(q => new QuestionDto
            {
                Id = q.Id,
                Text = q.Text,
                Options = q.Options.Select(o => new OptionDto
                {
                    Id = o.Id,
                    Text = o.Text,
                    IsCorrect = o.IsCorrect // Used by the frontend to reveal correctness immediately, one question at a time
                }).ToList()
            }).ToList()
        };

        return Ok(quizDto);
    }

    // POST: api/Quizzes (Create Quiz)
    [HttpPost]
    [Authorize(Roles = "Admin,Creator")]
    public async Task<ActionResult<QuizDto>> CreateQuiz([FromBody] CreateQuizDto dto)
    {
        if (!ModelState.IsValid)
            return BadRequest(ModelState);

        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);

        var quiz = new Quiz
        {
            Title = dto.Title,
            Description = dto.Description,
            CategoryId = dto.CategoryId,
            TimeLimitInMinutes = dto.TimeLimitInMinutes,
            PassingPercentage = dto.PassingPercentage is > 0 and <= 100 ? dto.PassingPercentage : 50,
            CreatorId = userId,
            Questions = dto.Questions.Select(q => new Question
            {
                Text = q.Text,
                Options = q.Options.Select(o => new Option
                {
                    Text = o.Text,
                    IsCorrect = o.IsCorrect
                }).ToList()
            }).ToList()
        };

        _context.Quizzes.Add(quiz);
        await _context.SaveChangesAsync();

        return CreatedAtAction(nameof(GetQuiz), new { id = quiz.Id }, new QuizDto
        {
            Id = quiz.Id,
            Title = quiz.Title,
            Description = quiz.Description,
            CategoryId = quiz.CategoryId,
            TimeLimitInMinutes = quiz.TimeLimitInMinutes ?? 0,
            PassingPercentage = quiz.PassingPercentage
        });
    }

    // POST: api/Quizzes/5/import-questions (Import Questions JSON)
    [HttpPost("{id}/import-questions")]
    [Authorize(Roles = "Admin,Creator")]
    public async Task<IActionResult> ImportQuestions(int id, [FromBody] ImportQuizQuestionsDto dto)
    {
        if (dto == null || dto.Questions == null || !dto.Questions.Any())
        {
            return BadRequest(new { message = "No valid questions were provided in the JSON payload." });
        }

        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? User.FindFirstValue("sub");
        var isAdmin = User.IsInRole("Admin");

        var quiz = await _context.Quizzes
            .Include(q => q.Questions)
            .FirstOrDefaultAsync(q => q.Id == id);

        if (quiz == null)
            return NotFound(new { message = "Quiz not found." });

        if (quiz.CreatorId != userId && !isAdmin)
            return Forbid();

        // Validate JSON Structure
        for (int i = 0; i < dto.Questions.Count; i++)
        {
            var q = dto.Questions[i];
            if (string.IsNullOrWhiteSpace(q.Text))
            {
                return BadRequest(new { message = $"Question at index {i} has empty question text." });
            }

            if (q.Options == null || q.Options.Count < 2)
            {
                return BadRequest(new { message = $"Question '{q.Text}' must contain at least 2 options." });
            }

            if (!q.Options.Any(o => o.IsCorrect))
            {
                return BadRequest(new { message = $"Question '{q.Text}' must have at least one correct option." });
            }
        }

        try
        {
            foreach (var importQ in dto.Questions)
            {
                var question = new Question
                {
                    QuizId = id,
                    Text = importQ.Text,
                    Options = importQ.Options.Select(o => new Option
                    {
                        Text = o.Text,
                        IsCorrect = o.IsCorrect
                    }).ToList()
                };

                _context.Questions.Add(question);
            }

            await _context.SaveChangesAsync();

            return Ok(new
            {
                message = $"Successfully imported {dto.Questions.Count} question(s) into the quiz.",
                importedCount = dto.Questions.Count
            });
        }
        catch (Exception ex)
        {
            var innerMessage = ex.InnerException != null ? ex.InnerException.Message : ex.Message;
            return StatusCode(500, new { message = $"Database Import Error: {innerMessage}" });
        }
    }

    // PUT: api/Quizzes/5
    [HttpPut("{id}")]
    [Authorize(Roles = "Admin,Creator")]   
    public async Task<IActionResult> UpdateQuiz(int id, [FromBody] UpdateQuizDto dto)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? User.FindFirstValue("sub");
        var isAdmin = User.IsInRole("Admin");

        var quiz = await _context.Quizzes
            .Include(q => q.Questions)
                .ThenInclude(q => q.Options)
            .FirstOrDefaultAsync(q => q.Id == id);

        if (quiz == null) return NotFound(new { message = "Quiz not found." });
        if (quiz.CreatorId != userId && !isAdmin) return Forbid();

        var categoryExists = await _context.Categories.AnyAsync(c => c.Id == dto.CategoryId);
        if (!categoryExists) return BadRequest(new { message = "Invalid CategoryId." });

        if (dto.Questions == null || !dto.Questions.Any())
            return BadRequest(new { message = "A quiz must have at least one question." });

        try
        {
            quiz.Title = dto.Title;
            quiz.Description = dto.Description;
            quiz.CategoryId = dto.CategoryId;
            quiz.TimeLimitInMinutes = dto.TimeLimitInMinutes;

            if (dto.PassingPercentage is > 0 and <= 100)
            {
                quiz.PassingPercentage = dto.PassingPercentage;
            }

            // Anything with an existing Id NOT present in the payload was removed
            // in the edit form — delete it and any answers that reference it.
            var incomingQuestionIds = dto.Questions
                .Where(q => q.Id.HasValue)
                .Select(q => q.Id!.Value)
                .ToHashSet();

            var questionsToRemove = quiz.Questions
                .Where(q => !incomingQuestionIds.Contains(q.Id))
                .ToList();

            if (questionsToRemove.Any())
            {
                var removedIds = questionsToRemove.Select(q => q.Id).ToList();
                var answersToRemove = await _context.UserQuizAnswers
                    .Where(a => removedIds.Contains(a.QuestionId))
                    .ToListAsync();

                if (answersToRemove.Any())
                    _context.UserQuizAnswers.RemoveRange(answersToRemove);

                _context.Questions.RemoveRange(questionsToRemove);
                foreach (var q in questionsToRemove) quiz.Questions.Remove(q);
            }

            foreach (var incomingQ in dto.Questions)
            {
                if (incomingQ.Id.HasValue)
                {
                    var existingQ = quiz.Questions.FirstOrDefault(q => q.Id == incomingQ.Id.Value);
                    if (existingQ == null) continue;

                    existingQ.Text = incomingQ.Text;

                    var incomingOptionIds = incomingQ.Options
                        .Where(o => o.Id.HasValue)
                        .Select(o => o.Id!.Value)
                        .ToHashSet();

                    var optionsToRemove = existingQ.Options
                        .Where(o => !incomingOptionIds.Contains(o.Id))
                        .ToList();

                    if (optionsToRemove.Any())
                    {
                        _context.Options.RemoveRange(optionsToRemove);
                        foreach (var o in optionsToRemove) existingQ.Options.Remove(o);
                    }

                    foreach (var incomingOpt in incomingQ.Options)
                    {
                        if (incomingOpt.Id.HasValue)
                        {
                            var existingOpt = existingQ.Options.FirstOrDefault(o => o.Id == incomingOpt.Id.Value);
                            if (existingOpt != null)
                            {
                                existingOpt.Text = incomingOpt.Text;
                                existingOpt.IsCorrect = incomingOpt.IsCorrect;
                            }
                        }
                        else
                        {
                            existingQ.Options.Add(new Option
                            {
                                Text = incomingOpt.Text,
                                IsCorrect = incomingOpt.IsCorrect
                            });
                        }
                    }
                }
                else
                {
                    quiz.Questions.Add(new Question
                    {
                        Text = incomingQ.Text,
                        Options = incomingQ.Options.Select(o => new Option
                        {
                            Text = o.Text,
                            IsCorrect = o.IsCorrect
                        }).ToList()
                    });
                }
            }

            await _context.SaveChangesAsync();
            return Ok(new { message = "Quiz updated successfully." });
        }
        catch (Exception ex)
        {
            var innerMessage = ex.InnerException != null ? ex.InnerException.Message : ex.Message;
            return StatusCode(500, new { message = $"Database Update Error: {innerMessage}" });
        }
    }

    [HttpPatch("{id}/passing-threshold")]
    [Authorize(Roles = "Admin,Creator")]
    public async Task<IActionResult> UpdatePassingThreshold(int id, [FromBody] UpdatePassingThresholdDto dto)
    {
        if (dto.PassingPercentage < 0 || dto.PassingPercentage > 100)
            return BadRequest(new { message = "Passing percentage must be between 0 and 100." });

        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        var isAdmin = User.IsInRole("Admin");

        var quiz = await _context.Quizzes.FindAsync(id);
        if (quiz == null)
            return NotFound(new { message = "Quiz not found." });

        if (quiz.CreatorId != userId && !isAdmin)
            return Forbid();

        quiz.PassingPercentage = dto.PassingPercentage;
        await _context.SaveChangesAsync();

        return Ok(new { message = $"Passing threshold updated to {dto.PassingPercentage}%.", passingPercentage = quiz.PassingPercentage });
    }

    // DELETE: api/Quizzes/5
    [HttpDelete("{id}")]
    [Authorize(Roles = "Admin,Creator")]
    public async Task<IActionResult> DeleteQuiz(int id)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        var isAdmin = User.IsInRole("Admin");

        var quiz = await _context.Quizzes.FirstOrDefaultAsync(q => q.Id == id);

        if (quiz == null)
        {
            return NotFound(new { message = "Quiz not found." });
        }

        if (!isAdmin && !string.IsNullOrEmpty(quiz.CreatorId) && quiz.CreatorId != userId)
        {
            return Forbid();
        }

        try
        {
            var attempts = await _context.UserQuizAttempts.Where(a => a.QuizId == id).ToListAsync();
            if (attempts.Any())
            {
                _context.UserQuizAttempts.RemoveRange(attempts);
            }

            _context.Quizzes.Remove(quiz);
            await _context.SaveChangesAsync();

            return Ok(new { message = "Quiz deleted successfully." });
        }
        catch (Exception ex)
        {
            return StatusCode(500, new { message = $"Database deletion error: {ex.InnerException?.Message ?? ex.Message}" });
        }
    }

    // POST: api/Quizzes/submit
    [HttpPost("submit")]
    [AllowAnonymous]
    public async Task<ActionResult<QuizResultDto>> SubmitQuiz([FromBody] QuizSubmissionDto submission)
    {
        var quiz = await _context.Quizzes
            .Include(q => q.Questions)
            .ThenInclude(q => q.Options)
            .FirstOrDefaultAsync(q => q.Id == submission.QuizId);

        if (quiz == null)
            return NotFound(new { message = "Quiz not found." });

        var completedAt = DateTime.UtcNow;

        if (quiz.TimeLimitInMinutes.HasValue && quiz.TimeLimitInMinutes.Value > 0)
        {
            var allowedDuration = TimeSpan.FromMinutes(quiz.TimeLimitInMinutes.Value);
            var gracePeriod = TimeSpan.FromSeconds(60);
            var timeTaken = completedAt - submission.StartedAt;

            if (timeTaken > (allowedDuration + gracePeriod))
            {
                return BadRequest(new
                {
                    message = "Time limit exceeded! Your submission was rejected because it took too long.",
                    timeTakenInSeconds = Math.Round(timeTaken.TotalSeconds),
                    allowedMinutes = quiz.TimeLimitInMinutes.Value
                });
            }
        }

        int score = 0;
        int totalQuestions = quiz.Questions.Count;
        var userAnswers = new List<UserQuizAnswer>();

        foreach (var question in quiz.Questions)
        {
            bool hasAnswered = submission.Answers.TryGetValue(question.Id, out int selectedOptionId);

            if (hasAnswered)
            {
                var correctOption = question.Options.FirstOrDefault(o => o.IsCorrect);
                bool isCorrect = correctOption != null && correctOption.Id == selectedOptionId;

                if (isCorrect)
                {
                    score++;
                }

                userAnswers.Add(new UserQuizAnswer
                {
                    QuestionId = question.Id,
                    SelectedOptionId = selectedOptionId,
                    IsCorrect = isCorrect
                });
            }
        }

        double percentage = totalQuestions > 0 ? (double)score / totalQuestions * 100 : 0;
        double passThreshold = quiz.PassingPercentage > 0 ? quiz.PassingPercentage : 50;
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);

        // Every submission is recorded now, including guests, so Admins can review guest attempts too.
        var attempt = new UserQuizAttempt
        {
            QuizId = quiz.Id,
            UserId = string.IsNullOrEmpty(userId) ? null : userId,
            GuestName = string.IsNullOrEmpty(userId)
                ? (string.IsNullOrWhiteSpace(submission.GuestName) ? "Guest" : submission.GuestName.Trim())
                : null,
            Score = score,
            TotalQuestions = totalQuestions,
            Percentage = percentage,
            StartedAt = submission.StartedAt,
            CompletedAt = completedAt,
            UserQuizAnswers = userAnswers
        };

        _context.UserQuizAttempts.Add(attempt);
        await _context.SaveChangesAsync();

        return Ok(new QuizResultDto
        {
            QuizId = quiz.Id,
            AttemptId = attempt.Id,
            Score = score,
            TotalQuestions = totalQuestions,
            Percentage = Math.Round(percentage, 2),
            PassingPercentage = passThreshold,
            Passed = percentage >= passThreshold,
            Message = percentage >= passThreshold ? "Congratulations! You passed!" : "Keep practicing!"
        });
    }

    // GET: api/Quizzes/attempts/{attemptId} (Detailed history: each question, chosen option, correct option)
    [HttpGet("attempts/{attemptId:int}")]
    public async Task<IActionResult> GetAttemptDetail(int attemptId)
    {
        var currentUserId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        var isAdmin = User.IsInRole("Admin");

        var attempt = await _context.UserQuizAttempts
            .Include(a => a.Quiz)
            .Include(a => a.UserQuizAnswers)
                .ThenInclude(uqa => uqa.Question)
                    .ThenInclude(q => q.Options)
            .Include(a => a.UserQuizAnswers)
                .ThenInclude(uqa => uqa.SelectedOption)
            .FirstOrDefaultAsync(a => a.Id == attemptId);

        if (attempt == null)
            return NotFound(new { message = "Attempt not found." });

        bool isGuestAttempt = string.IsNullOrEmpty(attempt.UserId);

        // Owners can view their own attempts; guest attempts and other users' attempts are Admin-only.
        if (!isAdmin && (isGuestAttempt || attempt.UserId != currentUserId))
            return Forbid();

        var detail = new
        {
            id = attempt.Id,
            quizId = attempt.QuizId,
            quizTitle = attempt.Quiz != null ? attempt.Quiz.Title : "Quiz",
            userId = attempt.UserId,
            guestName = attempt.GuestName,
            isGuest = isGuestAttempt,
            score = attempt.Score,
            totalQuestions = attempt.TotalQuestions,
            percentage = attempt.Percentage,
            startedAt = attempt.StartedAt,
            completedAt = attempt.CompletedAt,
            questions = attempt.UserQuizAnswers.Select(uqa => new
            {
                questionId = uqa.QuestionId,
                questionText = uqa.Question != null ? uqa.Question.Text : "Question",
                options = uqa.Question != null
                    ? uqa.Question.Options.Select(o => new { id = o.Id, text = o.Text }).ToList()
                    : null,
                selectedOptionId = uqa.SelectedOptionId,
                selectedOptionText = uqa.SelectedOption != null ? uqa.SelectedOption.Text : "Not Answered",
                correctOptionId = uqa.Question != null && uqa.Question.Options.Any(o => o.IsCorrect)
                    ? uqa.Question.Options.First(o => o.IsCorrect).Id
                    : (int?)null,
                correctOptionText = uqa.Question != null && uqa.Question.Options.Any(o => o.IsCorrect)
                    ? uqa.Question.Options.First(o => o.IsCorrect).Text
                    : "N/A",
                isCorrect = uqa.IsCorrect
            }).ToList()
        };

        return Ok(detail);
    }

    // GET: api/Quizzes/attempts/all (Admin: every attempt, including guests)
    [HttpGet("attempts/all")]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> GetAllAttempts(
        [FromQuery] int? quizId,
        [FromQuery] bool? guestsOnly,
        [FromQuery] int pageNumber = 1,
        [FromQuery] int pageSize = 20)
    {
        pageNumber = pageNumber < 1 ? 1 : pageNumber;
        pageSize = pageSize > 100 ? 100 : (pageSize < 1 ? 20 : pageSize);

        var query = _context.UserQuizAttempts
            .Include(a => a.Quiz)
            .AsQueryable();

        if (quizId.HasValue)
            query = query.Where(a => a.QuizId == quizId.Value);

        if (guestsOnly == true)
            query = query.Where(a => a.UserId == null);

        var totalCount = await query.CountAsync();

        var items = await query
            .OrderByDescending(a => a.CompletedAt)
            .Skip((pageNumber - 1) * pageSize)
            .Take(pageSize)
            .Select(a => new
            {
                id = a.Id,
                quizId = a.QuizId,
                quizTitle = a.Quiz != null ? a.Quiz.Title : "Quiz",
                userId = a.UserId,
                guestName = a.GuestName,
                isGuest = a.UserId == null,
                score = a.Score,
                totalQuestions = a.TotalQuestions,
                percentage = a.Percentage,
                completedAt = a.CompletedAt
            })
            .ToListAsync();

        return Ok(new { items, totalCount, pageNumber, pageSize });
    }

    // GET: api/Quizzes/user-attempts/{userId}
    [HttpGet("user-attempts/{userId}")]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> GetUserAttempts(string userId)
    {
        var attempts = await _context.UserQuizAttempts
            .Include(a => a.Quiz)
            .Include(a => a.UserQuizAnswers)
                .ThenInclude(uqa => uqa.Question)
                    .ThenInclude(q => q.Options)
            .Include(a => a.UserQuizAnswers)
                .ThenInclude(uqa => uqa.SelectedOption)
            .Where(a => a.UserId == userId)
            .OrderByDescending(a => a.CompletedAt)
            .Select(a => new
            {
                id = a.Id,
                quizTitle = a.Quiz != null ? a.Quiz.Title : "Quiz",
                score = a.Score,
                totalQuestions = a.TotalQuestions,
                percentage = a.Percentage,
                startedAt = a.StartedAt,
                completedAt = a.CompletedAt,
                answers = a.UserQuizAnswers.Select(uqa => new
                {
                    questionText = uqa.Question != null ? uqa.Question.Text : "Question",
                    selectedOptionText = uqa.SelectedOption != null ? uqa.SelectedOption.Text : "Not Answered",
                    correctOptionText = uqa.Question != null && uqa.Question.Options.Any(o => o.IsCorrect)
                        ? uqa.Question.Options.First(o => o.IsCorrect).Text
                        : "N/A",
                    isCorrect = uqa.IsCorrect
                }).ToList()
            })
            .ToListAsync();

        return Ok(attempts);
    }

    // GET: api/Quizzes/my-attempts
    [HttpGet("my-attempts")]
    public async Task<IActionResult> GetMyAttempts()
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrEmpty(userId))
        {
            return Unauthorized(new { message = "User identity not found in token." });
        }

        var attempts = await _context.UserQuizAttempts
            .Include(a => a.Quiz)
            .Include(a => a.UserQuizAnswers)
                .ThenInclude(uqa => uqa.Question)
                    .ThenInclude(q => q.Options)
            .Include(a => a.UserQuizAnswers)
                .ThenInclude(uqa => uqa.SelectedOption)
            .Where(a => a.UserId == userId)
            .OrderByDescending(a => a.CompletedAt)
            .Select(a => new
            {
                id = a.Id,
                quizId = a.QuizId,
                quizTitle = a.Quiz != null ? a.Quiz.Title : "Quiz",
                score = a.Score,
                totalQuestions = a.TotalQuestions,
                percentage = a.Percentage,
                startedAt = a.StartedAt,
                completedAt = a.CompletedAt,
                answers = a.UserQuizAnswers.Select(uqa => new
                {
                    questionText = uqa.Question != null ? uqa.Question.Text : "Question",
                    selectedOptionText = uqa.SelectedOption != null ? uqa.SelectedOption.Text : "Not Answered",
                    correctOptionText = uqa.Question != null && uqa.Question.Options.Any(o => o.IsCorrect)
                        ? uqa.Question.Options.First(o => o.IsCorrect).Text
                        : "N/A",
                    isCorrect = uqa.IsCorrect
                }).ToList()
            })
            .ToListAsync();

        return Ok(attempts);
    }

    // GET: api/Quizzes/my-progress
    [HttpGet("my-progress")]
    public async Task<IActionResult> GetMyProgress()
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrEmpty(userId))
            return Unauthorized(new { message = "User identity not found in token." });

        var attempts = await _context.UserQuizAttempts
            .Where(a => a.UserId == userId)
            .Select(a => new
            {
                a.Id,
                a.QuizId,
                quizTitle = a.Quiz != null ? a.Quiz.Title : "Quiz",
                categoryName = a.Quiz != null && a.Quiz.Category != null
                    ? a.Quiz.Category.Name
                    : "Uncategorized",
                passingPercentage = a.Quiz != null && a.Quiz.PassingPercentage > 0
                    ? a.Quiz.PassingPercentage
                    : 50,
                a.Score,
                a.TotalQuestions,
                a.Percentage,
                a.CompletedAt,
                correctAnswers = a.UserQuizAnswers.Count(answer => answer.IsCorrect),
                answeredQuestions = a.UserQuizAnswers.Count()
            })
            .OrderBy(a => a.CompletedAt)
            .ToListAsync();

        if (attempts.Count == 0)
        {
            return Ok(new
            {
                quizzesCompleted = 0,
                totalAttempts = 0,
                averageScore = 0d,
                passRate = 0d,
                bestScore = (object?)null,
                recentScores = Array.Empty<object>(),
                categoryPerformance = Array.Empty<object>(),
                correctAnswers = 0,
                incorrectAnswers = 0,
                improvementPercentagePoints = 0d,
                improvementOverTime = Array.Empty<object>()
            });
        }

        var passedAttempts = attempts.Count(a => a.Percentage >= a.passingPercentage);
        var bestAttempt = attempts
            .OrderByDescending(a => a.Percentage)
            .ThenByDescending(a => a.CompletedAt)
            .First();
        // Compare equally sized, non-overlapping windows. Using all available
        // attempts in both windows makes the result permanently zero for users
        // with only two or three attempts.
        var comparisonWindow = attempts.Count > 1
            ? Math.Min(3, Math.Max(1, attempts.Count / 2))
            : 1;
        var firstAverage = attempts.Take(comparisonWindow).Average(a => a.Percentage);
        var latestAverage = attempts.TakeLast(comparisonWindow).Average(a => a.Percentage);

        var categoryPerformance = attempts
            .GroupBy(a => a.categoryName)
            .Select(group => new
            {
                categoryName = group.Key,
                attempts = group.Count(),
                averageScore = Math.Round(group.Average(a => a.Percentage), 1),
                passRate = Math.Round(group.Count(a => a.Percentage >= a.passingPercentage) * 100d / group.Count(), 1)
            })
            .OrderByDescending(category => category.averageScore)
            .ToList();

        var recentScores = attempts
            .OrderByDescending(a => a.CompletedAt)
            .Take(5)
            .Select(a => new
            {
                a.quizTitle,
                score = Math.Round(a.Percentage, 1),
                a.CompletedAt
            })
            .ToList();

        var improvementOverTime = attempts
            .TakeLast(12)
            .Select((attempt, index) => new
            {
                attemptNumber = attempts.Count - Math.Min(12, attempts.Count) + index + 1,
                attempt.quizTitle,
                score = Math.Round(attempt.Percentage, 1),
                attempt.CompletedAt
            })
            .ToList();

        var correctAnswers = attempts.Sum(a => a.correctAnswers);
        var answeredQuestions = attempts.Sum(a => a.answeredQuestions);

        return Ok(new
        {
            quizzesCompleted = attempts.Select(a => a.QuizId).Distinct().Count(),
            totalAttempts = attempts.Count,
            averageScore = Math.Round(attempts.Average(a => a.Percentage), 1),
            passRate = Math.Round(passedAttempts * 100d / attempts.Count, 1),
            bestScore = new
            {
                bestAttempt.quizTitle,
                score = Math.Round(bestAttempt.Percentage, 1),
                rawScore = bestAttempt.Score,
                bestAttempt.TotalQuestions,
                bestAttempt.CompletedAt
            },
            recentScores,
            categoryPerformance,
            correctAnswers,
            incorrectAnswers = Math.Max(0, answeredQuestions - correctAnswers),
            improvementPercentagePoints = attempts.Count > 1
                ? Math.Round(latestAverage - firstAverage, 1)
                : 0,
            improvementWindowSize = comparisonWindow,
            improvementOverTime
        });
    }

    // GET: api/Quizzes/{id}/leaderboard
    [HttpGet("{id}/leaderboard")]
    [AllowAnonymous]
    public async Task<ActionResult<IEnumerable<LeaderboardEntryDto>>> GetQuizLeaderboard(int id, [FromQuery] int top = 10)
    {
        var quizExists = await _context.Quizzes.AnyAsync(q => q.Id == id);
        if (!quizExists)
        {
            return NotFound(new { message = "Quiz not found." });
        }

        var leaderboard = await _context.UserQuizAttempts
            .Where(a => a.QuizId == id && a.UserId != null) // Guests don't have a stable identity, so they're excluded from the leaderboard
            .GroupBy(a => a.UserId)
            .Select(g => g.OrderByDescending(a => a.Percentage)
                          .ThenBy(a => a.CompletedAt)
                          .Select(a => new LeaderboardEntryDto
                          {
                              UserId = a.UserId,
                              UserName = a.User != null && a.User.UserName != null ? a.User.UserName : "Unknown User",
                              HighestScore = a.Score,
                              TotalQuestions = a.TotalQuestions,
                              HighestPercentage = a.Percentage,
                              AchievedAt = a.CompletedAt
                          })
                          .FirstOrDefault())
            .Where(l => l != null)
            .OrderByDescending(l => l!.HighestPercentage)
            .ThenBy(l => l!.AchievedAt)
            .Take(top)
            .ToListAsync();

        return Ok(leaderboard);
    }

    // POST: api/Quizzes/5/generate-ai-questions
    [HttpPost("{id}/generate-ai-questions")]
    [Authorize(Roles = "Admin,Creator")]
    public async Task<IActionResult> GenerateAiQuestions(
        int id,
        [FromBody] GenerateAiQuestionsDto dto,
        [FromServices] IConfiguration config,
        [FromServices] IHttpClientFactory httpClientFactory,
        CancellationToken cancellationToken)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? User.FindFirstValue("sub");
        var isAdmin = User.IsInRole("Admin");

        var quiz = await _context.Quizzes.Include(q => q.Questions).FirstOrDefaultAsync(q => q.Id == id);
        if (quiz == null) return NotFound(new { message = "Quiz not found." });
        if (quiz.CreatorId != userId && !isAdmin) return Forbid();

        var apiKey = config["Gemini:ApiKey"];
        if (string.IsNullOrWhiteSpace(apiKey))
            return StatusCode(StatusCodes.Status503ServiceUnavailable,
                new { message = "AI question generation is not configured." });

        // 1. Construct the strict prompt for Gemini
        var prompt = $@"
            Generate exactly {dto.QuestionCount} multiple-choice questions about '{dto.Topic}' at a '{dto.Difficulty}' difficulty level.
            Each question must have exactly four distinct, non-empty options and exactly one correct option.
            Avoid ambiguous wording, trick questions, duplicate questions, and options such as ""all of the above"".
            Return only the requested JSON.
            Each object must strictly match this schema:
            [
              {{
                ""Text"": ""The question text here"",
                ""Options"": [
                  {{ ""Text"": ""Option 1"", ""IsCorrect"": false }},
                  {{ ""Text"": ""Option 2"", ""IsCorrect"": true }},
                  {{ ""Text"": ""Option 3"", ""IsCorrect"": false }},
                  {{ ""Text"": ""Option 4"", ""IsCorrect"": false }}
                ]
              }}
            ]";

        var requestBody = new
        {
            contents = new[]
            {
                new { parts = new[] { new { text = prompt } } }
            },
            generationConfig = new
            {
                responseMimeType = "application/json",
                responseSchema = new
                {
                    type = "ARRAY",
                    minItems = dto.QuestionCount,
                    maxItems = dto.QuestionCount,
                    items = new
                    {
                        type = "OBJECT",
                        required = new[] { "text", "options" },
                        properties = new
                        {
                            Text = new { type = "STRING" },
                            Options = new
                            {
                                type = "ARRAY",
                                minItems = 4,
                                maxItems = 4,
                                items = new
                                {
                                    type = "OBJECT",
                                    required = new[] { "text", "isCorrect" },
                                    properties = new
                                    {
                                        Text = new { type = "STRING" },
                                        IsCorrect = new { type = "BOOLEAN" }
                                    }
                                }
                            }
                        }
                    }
                }
            }
        };

        try
        {
            // 2. Call the Gemini API
            var client = httpClientFactory.CreateClient("Gemini");
            client.DefaultRequestHeaders.Add("x-goog-api-key", apiKey);
            const string geminiUrl = "v1beta/models/gemini-2.5-flash:generateContent";

            var response = await client.PostAsJsonAsync(geminiUrl, requestBody, cancellationToken);
            if (!response.IsSuccessStatusCode)
            {
                var providerError = await response.Content.ReadAsStringAsync(cancellationToken);
                var providerMessage = "No additional details were returned.";

                try
                {
                    using var errorDocument = System.Text.Json.JsonDocument.Parse(providerError);
                    if (errorDocument.RootElement.TryGetProperty("error", out var error) &&
                        error.TryGetProperty("message", out var message))
                    {
                        providerMessage = message.GetString() ?? providerMessage;
                    }
                }
                catch (System.Text.Json.JsonException)
                {
                    // Keep the generic detail when the provider response is not JSON.
                }

                return StatusCode(StatusCodes.Status502BadGateway,
                    new
                    {
                        message = $"The AI provider rejected the request (HTTP {(int)response.StatusCode}): {providerMessage}"
                    });
            }

            var responseJson = await response.Content.ReadAsStringAsync(cancellationToken);

            // 3. Extract the text from the Gemini response structure
            using var document = System.Text.Json.JsonDocument.Parse(responseJson);
            var generatedText = document.RootElement
                .GetProperty("candidates")[0]
                .GetProperty("content")
                .GetProperty("parts")[0]
                .GetProperty("text").GetString();

            if (string.IsNullOrWhiteSpace(generatedText))
                return StatusCode(500, new { message = "AI returned an empty response." });

            // 4. Clean and deserialize the AI's JSON output
            var cleanJson = generatedText.Replace("```json", "").Replace("```", "").Trim();
            var aiQuestions = System.Text.Json.JsonSerializer.Deserialize<List<AiGeneratedQuestion>>(
                cleanJson,
                new System.Text.Json.JsonSerializerOptions { PropertyNameCaseInsensitive = true }
            );

            if (aiQuestions == null || aiQuestions.Count != dto.QuestionCount ||
                aiQuestions.Any(q => string.IsNullOrWhiteSpace(q.Text) || q.Options.Count != 4 ||
                    q.Options.Count(o => o.IsCorrect) != 1 || q.Options.Any(o => string.IsNullOrWhiteSpace(o.Text)) ||
                    q.Options.Select(o => o.Text.Trim()).Distinct(StringComparer.OrdinalIgnoreCase).Count() != 4))
                return StatusCode(StatusCodes.Status502BadGateway,
                    new { message = "The AI returned questions in an invalid format. Please try again." });

            return Ok(new
            {
                message = $"Generated {aiQuestions.Count} question drafts. Review them before saving.",
                generatedCount = aiQuestions.Count,
                questions = aiQuestions.Select(q => new
                {
                    text = q.Text.Trim(),
                    options = q.Options.Select(o => new
                    {
                        text = o.Text.Trim(),
                        isCorrect = o.IsCorrect
                    })
                })
            });
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            return StatusCode(499, new { message = "AI question generation was cancelled." });
        }
        catch (HttpRequestException)
        {
            return StatusCode(StatusCodes.Status502BadGateway,
                new { message = "The AI provider could not be reached. Please try again." });
        }
        catch (System.Text.Json.JsonException)
        {
            return StatusCode(StatusCodes.Status502BadGateway,
                new { message = "The AI provider returned an unreadable response. Please try again." });
        }
    }


    // PATCH: api/Quizzes/5/category
    [HttpPatch("{id}/category")]
    [Authorize(Roles = "Admin,Creator")]
    public async Task<IActionResult> UpdateQuizCategory(int id, [FromBody] UpdateQuizCategoryDto dto)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        var isAdmin = User.IsInRole("Admin");

        var quiz = await _context.Quizzes.FindAsync(id);
        if (quiz == null)
            return NotFound(new { message = "Quiz not found." });

        if (quiz.CreatorId != userId && !isAdmin)
            return Forbid();

        var categoryExists = await _context.Categories.AnyAsync(c => c.Id == dto.CategoryId);
        if (!categoryExists)
            return BadRequest(new { message = "Invalid CategoryId." });

        quiz.CategoryId = dto.CategoryId;
        await _context.SaveChangesAsync();

        return Ok(new { message = "Quiz moved to the new category.", categoryId = quiz.CategoryId });
    }
}
