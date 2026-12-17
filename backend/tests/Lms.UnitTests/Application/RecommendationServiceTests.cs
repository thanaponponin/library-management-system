using Lms.Application.Abstractions.Persistence;
using Lms.Application.Abstractions.Security;
using Lms.Application.Features.Recommendations;
using Lms.Domain.Entities;
using Lms.UnitTests.TestSupport;
using Microsoft.Extensions.Logging.Abstractions;
using NSubstitute;

namespace Lms.UnitTests.Application;

public class RecommendationServiceTests
{
    private readonly ILoanRepository _loans = Substitute.For<ILoanRepository>();
    private readonly IBookRepository _books = Substitute.For<IBookRepository>();
    private readonly ICurrentUser _currentUser = Substitute.For<ICurrentUser>();

    public RecommendationServiceTests()
    {
        _currentUser.UserId.Returns(10);
        _currentUser.RequireUserId().Returns(10);
        _books.GetBorrowCountsAsync(Arg.Any<IReadOnlyCollection<int>>(), Arg.Any<CancellationToken>())
            .Returns(new Dictionary<int, int>());
        _books.GetMostBorrowedAvailableAsync(Arg.Any<IReadOnlyCollection<int>>(), Arg.Any<int>(), Arg.Any<CancellationToken>())
            .Returns([]);
    }

    private ContentBasedRecommendationService CreateSut() =>
        new(_loans, _books, _currentUser, NullLogger<ContentBasedRecommendationService>.Instance);

    [Fact]
    public async Task Books_by_a_favourite_author_rank_above_books_that_only_share_a_category()
    {
        _loans.GetBooksBorrowedByUserAsync(10, Arg.Any<CancellationToken>())
            .Returns([TestData.Book(1, author: "Robert C. Martin", categoryId: 1)]);
        var sameCategory = TestData.Book(2, author: "Someone Else", categoryId: 1, title: "A Same Category");
        var sameAuthor = TestData.Book(3, author: "Robert C. Martin", categoryId: 1, title: "Z Same Author");
        _books.GetRecommendationCandidatesAsync(Arg.Any<IReadOnlyCollection<int>>(), Arg.Any<IReadOnlyCollection<int>>(),
                Arg.Any<IReadOnlyCollection<string>>(), Arg.Any<int>(), Arg.Any<CancellationToken>())
            .Returns([sameCategory, sameAuthor]);

        var result = await CreateSut().GetForCurrentUserAsync(5);

        Assert.Equal([3, 2], result.Select(r => r.Book.Id));
        Assert.Contains("Robert C. Martin", result[0].Reason);
    }

    [Fact]
    public async Task New_users_get_popular_books()
    {
        _loans.GetBooksBorrowedByUserAsync(10, Arg.Any<CancellationToken>()).Returns(new List<Book>());
        _books.GetMostBorrowedAvailableAsync(Arg.Any<IReadOnlyCollection<int>>(), 3, Arg.Any<CancellationToken>())
            .Returns([TestData.Book(7)]);

        var result = await CreateSut().GetForCurrentUserAsync(3);

        var only = Assert.Single(result);
        Assert.Equal(7, only.Book.Id);
        Assert.Equal("Popular with other readers", only.Reason);
    }
}
