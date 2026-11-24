using Library.Models;
using Library.Services;
using Xunit;

namespace Library.Tests;

// LibraryService uses relative CSV paths. Keep tests in one non-parallel
// collection because each test temporarily changes the process working directory.
[CollectionDefinition("LibraryService tests", DisableParallelization = true)]
public sealed class LibraryServiceTestCollection { }

[Collection("LibraryService tests")]
public class LibraryServiceTests : IDisposable
{
    private readonly string originalDirectory;
    private readonly string testDirectory;
    private readonly LibraryService service;

    public LibraryServiceTests()
    {
        originalDirectory = Directory.GetCurrentDirectory();
        testDirectory = Path.Combine(Path.GetTempPath(), "LibraryTests_" + Guid.NewGuid());
        Directory.CreateDirectory(Path.Combine(testDirectory, "Data"));
        Directory.SetCurrentDirectory(testDirectory);

        File.WriteAllText(Path.Combine("Data", "Books.csv"), string.Empty);
        File.WriteAllText(Path.Combine("Data", "Users.csv"), string.Empty);

        service = new LibraryService();
    }

    public void Dispose()
    {
        Directory.SetCurrentDirectory(originalDirectory);
        if (Directory.Exists(testDirectory))
        {
            Directory.Delete(testDirectory, recursive: true);
        }
    }

    [Fact]
    public void AddBook_AddsBookAndAssignsId()
    {
        // Arrange
        var book = new Book { Title = "Clean Code", Author = "Robert Martin", ISBN = "111" };

        // Act
        service.AddBook(book);

        // Assert
        Assert.Equal(1, book.Id);
        Assert.Single(service.GetBooks());
        Assert.Equal("Clean Code", service.GetBooks().Keys.Single().Title);
    }

    [Fact]
    public void EditBook_UpdatesExistingBook()
    {
        // Arrange
        var book = new Book { Title = "Old Title", Author = "Old Author", ISBN = "111" };
        service.AddBook(book);
        var updated = new Book { Id = book.Id, Title = "New Title", Author = "New Author", ISBN = "222" };

        // Act
        service.EditBook(updated);

        // Assert
        var result = service.GetBook(book.Id);
        Assert.NotNull(result);
        Assert.Equal("New Title", result.Title);
        Assert.Equal("New Author", result.Author);
        Assert.Equal("222", result.ISBN);
    }

    [Fact]
    public void ReadBooks_LoadsBooksFromCsv()
    {
        // Arrange
        File.WriteAllLines(Path.Combine("Data", "Books.csv"), new[]
        {
            "7,The Hobbit,J.R.R. Tolkien,9780000000001",
            "8,Dune,Frank Herbert,9780000000002"
        });

        // Act
        var newService = new LibraryService();

        // Assert
        Assert.NotNull(newService.GetBook(7));
        Assert.Equal("The Hobbit", newService.GetBook(7)!.Title);
        Assert.Equal("Dune", newService.GetBook(8)!.Title);
    }

    [Fact]
    public void DeleteBook_RemovesOnlySelectedCopy()
    {
        // Arrange
        var firstCopy = new Book { Title = "Dune", Author = "Frank Herbert", ISBN = "123" };
        var secondCopy = new Book { Title = "Dune", Author = "Frank Herbert", ISBN = "123" };
        service.AddBook(firstCopy);
        service.AddBook(secondCopy);

        // Act
        service.DeleteBook(firstCopy.Id);

        // Assert
        Assert.Null(service.GetBook(firstCopy.Id));
        Assert.NotNull(service.GetBook(secondCopy.Id));
        Assert.Equal(1, service.CountCopies("123"));
    }

    [Fact]
    public void DeleteAllCopies_RemovesEveryCopyWithMatchingIsbn()
    {
        // Arrange
        service.AddBook(new Book { Title = "Dune", Author = "Frank Herbert", ISBN = "123" });
        service.AddBook(new Book { Title = "Dune", Author = "Frank Herbert", ISBN = "123" });
        service.AddBook(new Book { Title = "Foundation", Author = "Isaac Asimov", ISBN = "456" });

        // Act
        service.DeleteAllCopies("123");

        // Assert
        Assert.Equal(0, service.CountCopies("123"));
        Assert.Equal(1, service.CountCopies("456"));
    }

    [Fact]
    public void AddUser_AddsUserAndAssignsId()
    {
        // Arrange
        var user = new User { Name = "Bao Nguyen", Email = "bao@example.com" };

        // Act
        service.AddUser(user);

        // Assert
        Assert.Equal(1, user.Id);
        Assert.Equal("Bao Nguyen", service.GetUser(user.Id)!.Name);
    }

    [Fact]
    public void EditUser_UpdatesExistingUser()
    {
        // Arrange
        var user = new User { Name = "Old Name", Email = "old@example.com" };
        service.AddUser(user);
        var updated = new User { Id = user.Id, Name = "New Name", Email = "new@example.com" };

        // Act
        service.EditUser(updated);

        // Assert
        var result = service.GetUser(user.Id);
        Assert.NotNull(result);
        Assert.Equal("New Name", result.Name);
        Assert.Equal("new@example.com", result.Email);
    }

    [Fact]
    public void DeleteUser_RemovesUser()
    {
        // Arrange
        var user = new User { Name = "Bao Nguyen", Email = "bao@example.com" };
        service.AddUser(user);

        // Act
        service.DeleteUser(user.Id);

        // Assert
        Assert.Null(service.GetUser(user.Id));
        Assert.Empty(service.GetUsers());
    }

    [Fact]
    public void BorrowBook_DecreasesAvailableCopiesAndAddsBorrowedBook()
    {
        // Arrange
        var user = new User { Name = "Bao Nguyen", Email = "bao@example.com" };
        var book = new Book { Title = "Dune", Author = "Frank Herbert", ISBN = "123" };
        service.AddUser(user);
        service.AddBook(book);

        // Act
        service.BorrowBook(user.Id, "123");

        // Assert
        Assert.Equal(0, service.CountAvailableCopies("123"));
        Assert.Single(service.GetBorrowedBooks(user.Id));
    }

    [Fact]
    public void ReturnBook_RemovesBookFromUsersBorrowedList()
    {
        // Arrange
        var user = new User { Name = "Bao Nguyen", Email = "bao@example.com" };
        var book = new Book { Title = "Dune", Author = "Frank Herbert", ISBN = "123" };
        service.AddUser(user);
        service.AddBook(book);
        service.BorrowBook(user.Id, "123");

        // Act
        service.ReturnBook(user.Id, book.Id);

        // Assert
        Assert.Empty(service.GetBorrowedBooks(user.Id));
        Assert.Equal(1, service.CountAvailableCopies("123"));
    }
}
