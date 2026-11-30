using FluentValidation;
using MediatR;
using Microsoft.EntityFrameworkCore;
using School_VerticalSlice.Infrastructure;
using School_VerticalSlice.Infrastructure.Services;
using School_VerticalSlice.Shared;

namespace School_VerticalSlice.Features.TeacherFeatures.QuizFeatures
{
    public record GetEssayAnswersResponse(
        int QuestionId,
        string? CorrectAnswer
    );

    public record GetEssayAnswersCommand(
        int QuizId
    ) : IRequest<Result<List<GetEssayAnswersResponse>>>;

    public class GetEssayAnswersValidator : AbstractValidator<GetEssayAnswersCommand>
    {
        public GetEssayAnswersValidator()
        {
            RuleFor(x => x.QuizId).GreaterThan(0);
        }
    }

    public class GetEssayAnswersHandler : IRequestHandler<GetEssayAnswersCommand, Result<List<GetEssayAnswersResponse>>>
    {
        private readonly ApplicationDbContext _context;
        private readonly ICurrentUserService _currentUser;

        public GetEssayAnswersHandler(ApplicationDbContext context, ICurrentUserService currentUser)
        {
            _context = context;
            _currentUser = currentUser;
        }

        public async Task<Result<List<GetEssayAnswersResponse>>> Handle(GetEssayAnswersCommand request, CancellationToken cancellationToken)
        {
            var currentUserId = _currentUser.UserId;

            var quizExistsForTeacher = await _context.Quizzes
                .AsNoTracking()
                .AnyAsync(q => q.Id == request.QuizId && q.TeacherId == currentUserId, cancellationToken);

            if (!quizExistsForTeacher)
                return Error.Unauthorized("You are not authorized to view this quiz or quiz was not found.");


            var essayQuestions = await _context.Questions
                .AsNoTracking()
                .Where(q => q.QuizId == request.QuizId && (q.Choices == null || q.Choices.Count == 0))
                .Select(q => new
                {
                    QuestionId = q.Id,
                    q.CorrectAnswer
                })
                .ToListAsync(cancellationToken);

            if (essayQuestions.Count == 0)
                return Error.NotFound("EssayQuestions.NotFound", "This quiz does not contain any essay questions.");
            

            var result = essayQuestions.Select(q =>
            {
                return new GetEssayAnswersResponse(
                    QuestionId: q.QuestionId,
                    CorrectAnswer: q.CorrectAnswer
                );
            }).ToList();

            return result;
        }
    }
}