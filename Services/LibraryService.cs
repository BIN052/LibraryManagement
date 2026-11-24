
using Library.Models;

namespace Library.Services;

public class LibraryService
{
    private const string BooksPath = "./Data/Books.csv";
    private const string UsersPath = "./Data/Users.csv";

    private readonly List<Book> books = new List<Book>();
    private readonly List<User> users = new List<User>();

    // Stores borrowed books for each user.
    private readonly Dictionary<User, List<Book>> borrowedBooks = new Dictionary<User, List<Book>>();

    // The service is a singleton, so every connected browser shares these lists.
    private readonly object _lock = new object();

    public LibraryService()
    {
        ReadBooks();
        ReadUsers();
    }

    public Dictionary<Book, int> GetBooks()
    {
        // Each row in Books.csv is one physical copy with its own Id.
        // Copies of the same book share an ISBN, not an Id.
        // Count only copies that aren't currently borrowed.
        var bookGroups = books
            .GroupBy(b => b.ISBN)
            .Select(bookGroup => new
            {
                Book = bookGroup.First(),
                Count = bookGroup.Count(b => !IsBorrowed(b))
            });

        return bookGroups.ToDictionary(
            group => group.Book,
            group => group.Count
        );
    }

    public List<User> GetUsers()
    {
        return users;
    }

    public Book? GetBook(int id)
    {
        return books.FirstOrDefault(b => b.Id == id);
    }

    public User? GetUser(int id)
    {
        return users.FirstOrDefault(u => u.Id == id);
    }

    // ----- Books -----

    public void AddBook(Book book)
    {
        lock (_lock)
        {
            book.Id = books.Count == 0 ? 1 : books.Max(b => b.Id) + 1;
            books.Add(book);
            WriteBooks();
        }
    }

    public void EditBook(Book updated)
    {
        lock (_lock)
        {
            var book = books.FirstOrDefault(b => b.Id == updated.Id);
            if (book == null) return;

            book.Title = updated.Title;
            book.Author = updated.Author;
            book.ISBN = updated.ISBN;

            WriteBooks();
        }
    }

    public int CountCopies(string isbn)
    {
        return books.Count(b => b.ISBN == isbn);
    }

    // Removes one copy (one row).
    public void DeleteBook(int id)
    {
        lock (_lock)
        {
            books.RemoveAll(b => b.Id == id);

            // Remove deleted books from borrowed lists.
            foreach (var borrowed in borrowedBooks.Values)
            {
                borrowed.RemoveAll(b => b.Id == id);
            }

            WriteBooks();
        }
    }

    // Removes every copy (every row) with this ISBN.
    public void DeleteAllCopies(string isbn)
    {
        lock (_lock)
        {
            books.RemoveAll(b => b.ISBN == isbn);

            // Remove deleted copies from borrowed lists.
            foreach (var borrowed in borrowedBooks.Values)
            {
                borrowed.RemoveAll(b => b.ISBN == isbn);
            }

            WriteBooks();
        }
    }

    // ----- Users -----

    public void AddUser(User user)
    {
        lock (_lock)
        {
            user.Id = users.Count == 0 ? 1 : users.Max(u => u.Id) + 1;
            users.Add(user);
            WriteUsers();
        }
    }

    public void EditUser(User updated)
    {
        lock (_lock)
        {
            var user = users.FirstOrDefault(u => u.Id == updated.Id);
            if (user == null) return;

            user.Name = updated.Name;
            user.Email = updated.Email;

            WriteUsers();
        }
    }

    public void DeleteUser(int id)
    {
        lock (_lock)
        {
            var user = users.FirstOrDefault(u => u.Id == id);
            if (user == null) return;

            users.Remove(user);

            // Remove this user's borrowing information.
            borrowedBooks.Remove(user);

            WriteUsers();
        }
    }

    // ----- Borrowing -----

    // Check whether a book is currently borrowed.
    private bool IsBorrowed(Book book)
    {
        return borrowedBooks.Values.Any(borrowed => borrowed.Contains(book));
    }

    // Get all borrowed books from all users.
    public Dictionary<User, List<Book>> GetBorrowedBooks()
    {
        return borrowedBooks;
    }

    // Get borrowed books for one specific user.
    public List<Book> GetBorrowedBooks(int userId)
    {
        var user = users.FirstOrDefault(u => u.Id == userId);

        // Return an empty list if the user does not exist
        // or the user has never borrowed a book.
        if (user == null || !borrowedBooks.ContainsKey(user))
        {
            return new List<Book>();
        }

        return borrowedBooks[user];
    }

    // Count only available copies of a book.
    public int CountAvailableCopies(string isbn)
    {
        return books.Count(b => b.ISBN == isbn && !IsBorrowed(b));
    }

    // Lend any available copy with this ISBN.
    public void BorrowBook(int userId, string isbn)
    {
        lock (_lock)
        {
            var user = users.FirstOrDefault(u => u.Id == userId);

            var copy = books.FirstOrDefault(
                b => b.ISBN == isbn && !IsBorrowed(b)
            );

            if (user == null || copy == null) return;

            // Create a borrowing list for this user if necessary.
            if (!borrowedBooks.ContainsKey(user))
            {
                borrowedBooks.Add(user, new List<Book>());
            }

            borrowedBooks[user].Add(copy);
        }
    }

    // Return a borrowed book using its Id.
    public void ReturnBook(int userId, int bookId)
    {
        lock (_lock)
        {
            var user = users.FirstOrDefault(u => u.Id == userId);

            // Check whether the user exists and has a borrowing list.
            if (user == null || !borrowedBooks.ContainsKey(user))
            {
                return;
            }

            // Remove the returned book from this user's borrowing list.
            borrowedBooks[user].RemoveAll(b => b.Id == bookId);
        }
    }

    // ----- CSV reading -----

    private void ReadBooks()
    {
        try
        {
            foreach (string line in File.ReadLines(BooksPath))
            {
                string[] fields = line.Replace("\"", "").Split(',');

                if (fields.Length >= 4)
                {
                    Book b = new Book
                    {
                        Id = int.Parse(fields[0].Trim()),
                        Title = string.Join(",", fields[1..^2]).Trim(),
                        Author = fields[^2].Trim(),
                        ISBN = fields[^1].Trim()
                    };

                    books.Add(b);
                }
            }
        }
        catch (Exception ex)
        {
            Console.WriteLine($"An error occurred: {ex.Message}");
        }
    }

    private void ReadUsers()
    {
        try
        {
            foreach (string line in File.ReadLines(UsersPath))
            {
                string[] fields = line.Replace("\"", "").Split(',');

                if (fields.Length >= 3)
                {
                    User u = new User
                    {
                        Id = int.Parse(fields[0].Trim()),
                        Name = string.Join(",", fields[1..^1]).Trim(),
                        Email = fields[^1].Trim()
                    };

                    users.Add(u);
                }
            }
        }
        catch (Exception ex)
        {
            Console.WriteLine($"An error occurred: {ex.Message}");
        }
    }

    // ----- CSV writing -----

    // Quotes are stripped everywhere. Commas are stripped from every field except
    // the title/name, which is the only field the readers above allow to contain commas.
    private void WriteBooks()
    {
        var lines = books.Select(b => string.Join(",",
            b.Id,
            b.Title.Replace("\"", ""),
            b.Author.Replace("\"", "").Replace(",", ""),
            b.ISBN.Replace("\"", "").Replace(",", "")));

        File.WriteAllLines(BooksPath, lines);
    }

    private void WriteUsers()
    {
        var lines = users.Select(u => string.Join(",",
            u.Id,
            u.Name.Replace("\"", ""),
            u.Email.Replace("\"", "").Replace(",", "")));

        File.WriteAllLines(UsersPath, lines);
    }
}
