using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Text.Json.Serialization;

public enum BookCollection
{
    Owned,
    Wishlist,
    LoanedOut,
    Favorites,
    Textbooks,
    Manga,
    Reference
}

public class Book
{
    public string Title { get; set; } = "";
    public string Author { get; set; } = "";
    public string Status { get; set; } = "Unread";
    public bool IsFavorite { get; set; } = false;
    public bool IsInSeries { get; set; } = false;
    public string SeriesName { get; set; } = "";
    public int SeriesNumber { get; set; } = 0;
    public string BookType { get; set; } = "";
    public string PhysicalType { get; set; } = "";
    public string DigitalType { get; set; } = "";
    public bool IsSpecialEdition { get; set; } = false;
    public List<BookCollection> Collections { get; set; } = new List<BookCollection>();
    public List<string> Tags { get; set; } = new List<string>();
    [JsonIgnore] public string SearchTitle { get; set; } = "";
    [JsonIgnore] public string SearchAuthor { get; set; } = "";
    [JsonIgnore] public string SearchSeries { get; set; } = "";
    [JsonIgnore] public string SearchFormat { get; set; } = "";
    [JsonIgnore] public string SearchTags { get; set; } = "";
    [JsonIgnore] public string SearchCollections { get; set; } = "";

    public override string ToString()
    {
        string seriesText = IsInSeries ? $"{SeriesName} (Book {SeriesNumber})" : "None";
        string formatText = "Unknown";

        if (BookType == "Digital")
        {
            formatText = $"Digital - {DigitalType}";
        }
        else if (BookType == "Physical")
        {
            if (PhysicalType == "Hardback")
            {
                string specialText = IsSpecialEdition ? "Special Edition" : "Standard Edition";
                formatText = $"Physical - {PhysicalType} - {specialText}";
            }
            else
            {
                formatText = $"Physical - {PhysicalType}";
            }
        }

        string collectionsText = Collections.Count > 0
            ? string.Join(", ", Collections.Select(Program.FormatCollectionName))
            : "None";

        string tagsText = Tags.Count > 0
            ? string.Join(", ", Tags)
            : "None";

        return
            $"{Title} by {Author}\n" +
            $"  Status: {Status}\n" +
            $"  Series: {seriesText}\n" +
            $"  Format: {formatText}\n" +
            $"  Collections: {collectionsText}\n" +
            $"  Tags: {tagsText}";
    }
}

internal class Program
{
    private static readonly string FilePath = "library.json";
    private static List<Book> Library = new List<Book>();
    private static Dictionary<string, List<Book>> BooksByTitle = new Dictionary<string, List<Book>>(StringComparer.OrdinalIgnoreCase);
    private static Dictionary<string, List<Book>> BooksByAuthor = new Dictionary<string, List<Book>>(StringComparer.OrdinalIgnoreCase);
    private static Dictionary<string, List<Book>> BooksBySeries = new Dictionary<string, List<Book>>(StringComparer.OrdinalIgnoreCase);

    private static readonly JsonSerializerOptions JsonOptions = new JsonSerializerOptions
    {
        WriteIndented = true,
        Converters = { new JsonStringEnumConverter() }
    };

    private static void Main(string[] args)
    {
        LoadLibrary();
        RebuildIndexes();
        AppDomain.CurrentDomain.ProcessExit += (sender, e) => { SaveLibrary(false); };
        RunMenu();
    }

    private static void RunMenu()
    {
        bool running = true;

        while (running)
        {
            Console.Clear();
            Console.WriteLine("+------------------------+\r\n|   Personal Library     |\r\n+------------------------+");
            Console.WriteLine("1. View all books");
            Console.WriteLine("2. Manage books");
            Console.WriteLine("3. Update reading status");
            Console.WriteLine("4. Search books");
            Console.WriteLine("5. View filtered list");
            Console.WriteLine("6. Save library");
            Console.WriteLine("7. Exit");
            Console.Write("Choose an option: ");

            switch (Console.ReadLine())
            {
                case "1":
                    ViewBooks(Library, "All Books");
                    break;
                case "2":
                    ManageBooks();
                    break;
                case "3":
                    UpdateReadingStatus();
                    break;
                case "4":
                    SearchBooks();
                    break;
                case "5":
                    ViewFiltered();
                    break;
                case "6":
                    SaveLibrary(true);
                    break;
                case "7":
                    SaveLibrary(false);
                    running = false;
                    break;
                default:
                    Pause("Invalid option.");
                    break;
            }
        }
    }

    private static void ManageBooks()
    {
        bool managing = true;

        while (managing)
        {
            Console.Clear();
            Console.WriteLine("=== Manage Books ===");
            Console.WriteLine("1. Add a book");
            Console.WriteLine("2. Edit a book");
            Console.WriteLine("3. Delete a book");
            Console.WriteLine("4. Set collections");
            Console.WriteLine("5. Favorite or unfavorite");
            Console.WriteLine("6. Back");
            Console.Write("Choose an option: ");

            switch (Console.ReadLine())
            {
                case "1":
                    AddBook();
                    break;
                case "2":
                    EditBook();
                    break;
                case "3":
                    DeleteBook();
                    break;
                case "4":
                    SetBookCollections();
                    break;
                case "5":
                    ToggleFavorite();
                    break;
                case "6":
                    managing = false;
                    break;
                default:
                    Pause("Invalid option.");
                    break;
            }
        }
    }

    private static void AddBook()
    {
        Console.Clear();
        Console.WriteLine("=== Add a Book ===");
        Console.Write("Title: ");
        string title = Console.ReadLine()?.Trim() ?? "";
        Console.Write("Author: ");
        string author = Console.ReadLine()?.Trim() ?? "";

        if (string.IsNullOrWhiteSpace(title) || string.IsNullOrWhiteSpace(author))
        {
            Pause("Title and author are required.");
            return;
        }

        bool isInSeries = ReadYesNo("Is it part of a series? (y/n): ");
        string seriesName = "";
        int seriesNumber = 0;

        if (isInSeries)
        {
            seriesName = ChooseOrEnterSeriesName();
            if (string.IsNullOrWhiteSpace(seriesName))
            {
                Pause("Series name is required.");
                return;
            }
            seriesNumber = ReadPositiveNumber("What number book is it in the series?: ");
        }

        string bookType = ReadPhysicalOrDigital();
        string physicalType = "";
        string digitalType = "";
        bool isSpecialEdition = false;

        if (bookType == "Physical")
        {
            physicalType = ReadPhysicalType();
            if (physicalType == "Hardback")
                isSpecialEdition = ReadYesNo("Is it a special edition? (y/n): ");
        }
        else
        {
            digitalType = ChooseOrEnterDigitalType();
            if (string.IsNullOrWhiteSpace(digitalType))
            {
                Pause("Digital type is required.");
                return;
            }
        }

        List<BookCollection> collections = ReadCollections();
        List<string> tags = ReadTags();

        Book newBook = new Book
        {
            Title = title,
            Author = author,
            Status = "Unread",
            IsFavorite = collections.Contains(BookCollection.Favorites),
            IsInSeries = isInSeries,
            SeriesName = seriesName,
            SeriesNumber = seriesNumber,
            BookType = bookType,
            PhysicalType = physicalType,
            DigitalType = digitalType,
            IsSpecialEdition = isSpecialEdition,
            Collections = collections,
            Tags = tags
        };

        RefreshBookSearchCache(newBook);
        Library.Add(newBook);
        RebuildIndexes();
        SaveLibrary(false);
        Pause("Book added and saved.");
    }

    private static void EditBook()
    {
        Console.Clear();
        if (!HasBooks()) return;

        Console.WriteLine("=== Edit a Book ===");
        ShowBookList();
        Console.Write("Enter book number to edit: ");

        int selectedIndex = ReadBookNumber();
        if (selectedIndex == -1)
        {
            Pause("Invalid book number.");
            return;
        }

        Book book = Library[selectedIndex];

        Console.Write($"Title ({book.Title}): ");
        string titleInput = (Console.ReadLine() ?? "").Trim();
        if (!string.IsNullOrWhiteSpace(titleInput)) book.Title = titleInput;

        Console.Write($"Author ({book.Author}): ");
        string authorInput = (Console.ReadLine() ?? "").Trim();
        if (!string.IsNullOrWhiteSpace(authorInput)) book.Author = authorInput;

        Console.Write($"Status ({book.Status}) [Unread/Reading/Read]: ");
        string statusInput = (Console.ReadLine() ?? "").Trim();
        if (!string.IsNullOrWhiteSpace(statusInput)) book.Status = statusInput;

        bool? favoriteInput = ReadOptionalYesNo($"Favorite ({(book.IsFavorite ? "Yes" : "No")})? (y/n, Enter to keep): ");
        if (favoriteInput.HasValue)
        {
            book.IsFavorite = favoriteInput.Value;
            if (book.IsFavorite && !book.Collections.Contains(BookCollection.Favorites))
                book.Collections.Add(BookCollection.Favorites);
            if (!book.IsFavorite && book.Collections.Contains(BookCollection.Favorites))
                book.Collections.Remove(BookCollection.Favorites);
        }

        bool? seriesInput = ReadOptionalYesNo($"In a series ({(book.IsInSeries ? "Yes" : "No")})? (y/n, Enter to keep): ");
        if (seriesInput.HasValue) book.IsInSeries = seriesInput.Value;

        if (book.IsInSeries)
        {
            Console.WriteLine($"Current series name: {book.SeriesName}");
            string newSeriesName = ChooseOrKeepSeriesName();
            if (!string.IsNullOrWhiteSpace(newSeriesName)) book.SeriesName = newSeriesName;

            int? newSeriesNumber = ReadOptionalPositiveNumber($"Series number ({book.SeriesNumber}) (Enter to keep): ");
            if (newSeriesNumber.HasValue) book.SeriesNumber = newSeriesNumber.Value;
        }
        else
        {
            book.SeriesName = "";
            book.SeriesNumber = 0;
        }

        string newBookType = ReadOptionalPhysicalOrDigital($"Format ({book.BookType}) [p/d, Enter to keep]: ");
        if (!string.IsNullOrWhiteSpace(newBookType)) book.BookType = newBookType;

        if (book.BookType == "Physical")
        {
            book.DigitalType = "";
            string newPhysicalType = ReadOptionalPhysicalType($"Physical type ({book.PhysicalType}) [paperback/hardback, Enter to keep]: ");
            if (!string.IsNullOrWhiteSpace(newPhysicalType)) book.PhysicalType = newPhysicalType;

            if (book.PhysicalType == "Hardback")
            {
                bool? specialEditionInput = ReadOptionalYesNo($"Special edition ({(book.IsSpecialEdition ? "Yes" : "No")})? (y/n, Enter to keep): ");
                if (specialEditionInput.HasValue) book.IsSpecialEdition = specialEditionInput.Value;
            }
            else
            {
                book.IsSpecialEdition = false;
            }
        }
        else if (book.BookType == "Digital")
        {
            book.PhysicalType = "";
            book.IsSpecialEdition = false;
            Console.WriteLine($"Current digital type: {book.DigitalType}");
            string newDigitalType = ChooseOrKeepDigitalType();
            if (!string.IsNullOrWhiteSpace(newDigitalType)) book.DigitalType = newDigitalType;
        }

        Console.WriteLine();
        Console.WriteLine($"Current collections: {(book.Collections.Count > 0 ? string.Join(", ", book.Collections.Select(FormatCollectionName)) : "None")}");
        bool editCollections = ReadYesNo("Edit collections? (y/n): ");
        if (editCollections)
        {
            book.Collections = ReadCollections();
            book.IsFavorite = book.Collections.Contains(BookCollection.Favorites);
        }

        Console.WriteLine();
        Console.WriteLine($"Current tags: {(book.Tags.Count > 0 ? string.Join(", ", book.Tags) : "None")}");
        bool editTags = ReadYesNo("Edit tags? (y/n): ");
        if (editTags) book.Tags = ReadTags();

        RefreshBookSearchCache(book);
        RebuildIndexes();
        SaveLibrary(false);
        Pause("Book updated and saved.");
    }

    private static void DeleteBook()
    {
        Console.Clear();
        if (!HasBooks()) return;

        ShowBookList();
        Console.Write("Enter book number to delete: ");

        int selectedIndex = ReadBookNumber();
        if (selectedIndex == -1)
        {
            Pause("Invalid book number.");
            return;
        }

        string removedTitle = Library[selectedIndex].Title;
        Library.RemoveAt(selectedIndex);
        RebuildIndexes();
        SaveLibrary(false);
        Pause($"Deleted: {removedTitle} and saved.");
    }

    private static void SetBookCollections()
    {
        Console.Clear();
        if (!HasBooks()) return;

        Console.WriteLine("=== Set Collections ===");
        ShowBookList();
        Console.Write("Enter book number to update: ");

        int selectedIndex = ReadBookNumber();
        if (selectedIndex == -1)
        {
            Pause("Invalid book number.");
            return;
        }

        Book book = Library[selectedIndex];

        Console.WriteLine();
        Console.WriteLine($"Current collections: {(book.Collections.Count > 0 ? string.Join(", ", book.Collections.Select(FormatCollectionName)) : "None")}");
        Console.WriteLine("Choose collections for this book.");
        Console.WriteLine("This will replace the current collection list.");

        book.Collections = ReadCollections();
        book.IsFavorite = book.Collections.Contains(BookCollection.Favorites);

        RefreshBookSearchCache(book);
        RebuildIndexes();
        SaveLibrary(false);
        Pause("Book collections updated and saved.");
    }

    private static void ToggleFavorite()
    {
        Console.Clear();
        if (!HasBooks()) return;

        ShowBookList();
        Console.Write("Enter book number to favorite/unfavorite: ");

        int selectedIndex = ReadBookNumber();
        if (selectedIndex == -1)
        {
            Pause("Invalid book number.");
            return;
        }

        Book book = Library[selectedIndex];
        book.IsFavorite = !book.IsFavorite;

        if (book.IsFavorite)
        {
            if (!book.Collections.Contains(BookCollection.Favorites))
                book.Collections.Add(BookCollection.Favorites);
        }
        else
        {
            if (book.Collections.Contains(BookCollection.Favorites))
                book.Collections.Remove(BookCollection.Favorites);
        }

        RefreshBookSearchCache(book);
        RebuildIndexes();
        SaveLibrary(false);

        string message = book.IsFavorite
            ? "Book favorited and saved."
            : "Book removed from favorites and saved.";

        Pause(message);
    }

    private static void UpdateReadingStatus()
    {
        Console.Clear();
        if (!HasBooks()) return;

        Console.WriteLine("=== Update Reading Status ===");
        ShowBookList();
        Console.Write("Enter book number to update: ");

        int selectedIndex = ReadBookNumber();
        if (selectedIndex == -1)
        {
            Pause("Invalid book number.");
            return;
        }

        Console.WriteLine("Choose a new status:");
        Console.WriteLine("1. Unread");
        Console.WriteLine("2. Reading");
        Console.WriteLine("3. Read");
        Console.Write("Option: ");

        string choice = Console.ReadLine() ?? "";
        string newStatus = "";

        switch (choice)
        {
            case "1":
                newStatus = "Unread";
                break;
            case "2":
                newStatus = "Reading";
                break;
            case "3":
                newStatus = "Read";
                break;
        }

        if (string.IsNullOrWhiteSpace(newStatus))
        {
            Pause("Invalid status option.");
            return;
        }

        Library[selectedIndex].Status = newStatus;
        SaveLibrary(false);
        Pause($"Book marked as {newStatus} and saved.");
    }

    private static void SearchBooks()
    {
        Console.Clear();
        Console.WriteLine("=== Search Books ===");
        Console.WriteLine("1. Title");
        Console.WriteLine("2. Author");
        Console.WriteLine("3. Status");
        Console.WriteLine("4. Favorite");
        Console.WriteLine("5. Series");
        Console.WriteLine("6. Format");
        Console.WriteLine("7. Collections");
        Console.WriteLine("8. Tags");
        Console.Write("Choose a search field: ");

        string choice = Console.ReadLine() ?? "";

        switch (choice)
        {
            case "1":
                SearchByTitle();
                break;
            case "2":
                SearchByAuthor();
                break;
            case "3":
                SearchByStatus();
                break;
            case "4":
                SearchByFavorite();
                break;
            case "5":
                SearchBySeries();
                break;
            case "6":
                SearchByFormat();
                break;
            case "7":
                SearchByCollection();
                break;
            case "8":
                SearchByTag();
                break;
            default:
                Pause("Invalid search option.");
                break;
        }
    }

    private static void SearchByTitle()
    {
        Console.Clear();
        Console.Write("Enter full title or keyword: ");
        string keyword = Console.ReadLine()?.Trim() ?? "";

        if (string.IsNullOrWhiteSpace(keyword))
        {
            Pause("Please enter a title.");
            return;
        }

        List<Book> results = TryExactLookup(BooksByTitle, keyword);
        if (results.Count == 0)
        {
            results = Library
                .Where(b => b.SearchTitle.IndexOf(keyword, StringComparison.OrdinalIgnoreCase) >= 0)
                .ToList();
        }

        ViewBooks(results, $"Title Search: {keyword}");
    }

    private static void SearchByAuthor()
    {
        Console.Clear();
        Console.Write("Enter full author or keyword: ");
        string keyword = Console.ReadLine()?.Trim() ?? "";

        if (string.IsNullOrWhiteSpace(keyword))
        {
            Pause("Please enter an author.");
            return;
        }

        List<Book> results = TryExactLookup(BooksByAuthor, keyword);
        if (results.Count == 0)
        {
            results = Library
                .Where(b => b.SearchAuthor.IndexOf(keyword, StringComparison.OrdinalIgnoreCase) >= 0)
                .ToList();
        }

        ViewBooks(results, $"Author Search: {keyword}");
    }

    private static void SearchByStatus()
    {
        Console.Clear();
        Console.Write("Enter status keyword: ");
        string keyword = Console.ReadLine()?.Trim() ?? "";

        if (string.IsNullOrWhiteSpace(keyword))
        {
            Pause("Please enter a status.");
            return;
        }

        var results = Library
            .Where(b => b.Status.IndexOf(keyword, StringComparison.OrdinalIgnoreCase) >= 0)
            .ToList();

        ViewBooks(results, $"Status Search: {keyword}");
    }

    private static void SearchByFavorite()
    {
        Console.Clear();
        Console.Write("Show favorites only? (y/n): ");
        string input = (Console.ReadLine() ?? "").Trim().ToLowerInvariant();

        if (input != "y" && input != "yes" && input != "n" && input != "no")
        {
            Pause("Please enter y or n.");
            return;
        }

        bool favoriteOnly = input == "y" || input == "yes";

        var results = Library
            .Where(b => b.IsFavorite == favoriteOnly)
            .ToList();

        ViewBooks(results, favoriteOnly ? "Favorites" : "Not Favorites");
    }

    private static void SearchBySeries()
    {
        Console.Clear();
        Console.Write("Enter full series name or keyword: ");
        string keyword = Console.ReadLine()?.Trim() ?? "";

        if (string.IsNullOrWhiteSpace(keyword))
        {
            Pause("Please enter a series.");
            return;
        }

        List<Book> results = TryExactLookup(BooksBySeries, keyword);
        if (results.Count == 0)
        {
            results = Library
                .Where(b => b.SearchSeries.IndexOf(keyword, StringComparison.OrdinalIgnoreCase) >= 0)
                .ToList();
        }

        ViewBooks(results, $"Series Search: {keyword}");
    }

    private static void SearchByFormat()
    {
        Console.Clear();
        Console.Write("Enter format keyword (Physical, Digital, Paperback, Hardback, Kindle, Google): ");
        string keyword = Console.ReadLine()?.Trim() ?? "";

        if (string.IsNullOrWhiteSpace(keyword))
        {
            Pause("Please enter a format.");
            return;
        }

        var results = Library
            .Where(b => b.SearchFormat.IndexOf(keyword, StringComparison.OrdinalIgnoreCase) >= 0)
            .ToList();

        ViewBooks(results, $"Format Search: {keyword}");
    }

    private static void SearchByCollection()
    {
        Console.Clear();
        Console.Write("Enter collection name: ");
        string keyword = Console.ReadLine()?.Trim() ?? "";

        if (string.IsNullOrWhiteSpace(keyword))
        {
            Pause("Please enter a collection.");
            return;
        }

        var results = Library
            .Where(b => b.SearchCollections.IndexOf(keyword, StringComparison.OrdinalIgnoreCase) >= 0)
            .ToList();

        ViewBooks(results, $"Collection Search: {keyword}");
    }

    private static void SearchByTag()
    {
        Console.Clear();
        Console.Write("Enter tag keyword: ");
        string keyword = Console.ReadLine()?.Trim() ?? "";

        if (string.IsNullOrWhiteSpace(keyword))
        {
            Pause("Please enter a tag.");
            return;
        }

        var results = Library
            .Where(b => b.SearchTags.IndexOf(keyword, StringComparison.OrdinalIgnoreCase) >= 0)
            .ToList();

        ViewBooks(results, $"Tag Search: {keyword}");
    }

    private static List<BookCollection> ReadCollections()
    {
        while (true)
        {
            Console.WriteLine();
            Console.WriteLine("Available collections:");
            var values = (BookCollection[])Enum.GetValues(typeof(BookCollection));

            for (int i = 0; i < values.Length; i++)
                Console.WriteLine($"{i + 1}. {FormatCollectionName(values[i])}");

            Console.Write("Enter collection numbers or names separated by commas (or press Enter for none): ");
            string input = (Console.ReadLine() ?? "").Trim();

            if (string.IsNullOrWhiteSpace(input))
                return new List<BookCollection>();

            var results = new List<BookCollection>();
            var parts = input.Split(new[] { ',' }, StringSplitOptions.RemoveEmptyEntries);
            bool isValid = true;

            foreach (string rawPart in parts)
            {
                string part = rawPart.Trim();

                if (int.TryParse(part, out int number))
                {
                    if (number >= 1 && number <= values.Length)
                    {
                        BookCollection selected = values[number - 1];
                        if (!results.Contains(selected))
                            results.Add(selected);
                    }
                    else
                    {
                        isValid = false;
                        break;
                    }
                }
                else
                {
                    string normalized = NormalizeCollectionInput(part);
                    bool matched = false;

                    foreach (BookCollection value in values)
                    {
                        if (NormalizeCollectionInput(FormatCollectionName(value)) == normalized ||
                            NormalizeCollectionInput(value.ToString()) == normalized)
                        {
                            if (!results.Contains(value))
                                results.Add(value);
                            matched = true;
                            break;
                        }
                    }

                    if (!matched)
                    {
                        isValid = false;
                        break;
                    }
                }
            }

            if (isValid)
                return results.OrderBy(c => FormatCollectionName(c)).ToList();

            Console.WriteLine("Invalid collection input. Please enter valid numbers or names separated by commas.");
        }
    }

    private static List<string> ReadTags()
    {
        Console.Write("Enter tags separated by commas (or press Enter for none): ");
        string input = Console.ReadLine() ?? "";
        return ParseTags(input);
    }

    private static List<string> ParseTags(string input)
    {
        return input
            .Split(new[] { ',' }, StringSplitOptions.RemoveEmptyEntries)
            .Select(tag => tag.Trim())
            .Where(tag => !string.IsNullOrWhiteSpace(tag))
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .OrderBy(tag => tag, StringComparer.OrdinalIgnoreCase)
            .ToList();
    }

    private static void RefreshBookSearchCache(Book book)
    {
        book.SearchTitle = book.Title ?? "";
        book.SearchAuthor = book.Author ?? "";
        book.SearchSeries = book.SeriesName ?? "";
        book.SearchFormat = $"{book.BookType} {book.PhysicalType} {book.DigitalType}";
        book.SearchTags = string.Join(" ", book.Tags);
        book.SearchCollections = string.Join(" ", book.Collections.Select(FormatCollectionName));
    }

    private static void RebuildIndexes()
    {
        BooksByTitle = new Dictionary<string, List<Book>>(StringComparer.OrdinalIgnoreCase);
        BooksByAuthor = new Dictionary<string, List<Book>>(StringComparer.OrdinalIgnoreCase);
        BooksBySeries = new Dictionary<string, List<Book>>(StringComparer.OrdinalIgnoreCase);

        foreach (Book book in Library)
        {
            RefreshBookSearchCache(book);
            AddToIndex(BooksByTitle, book.Title, book);
            AddToIndex(BooksByAuthor, book.Author, book);
            AddToIndex(BooksBySeries, book.SeriesName, book);
        }
    }

    private static void AddToIndex(Dictionary<string, List<Book>> index, string key, Book book)
    {
        if (string.IsNullOrWhiteSpace(key)) return;

        if (!index.TryGetValue(key, out List<Book> list))
        {
            list = new List<Book>();
            index[key] = list;
        }

        list.Add(book);
    }

    private static List<Book> TryExactLookup(Dictionary<string, List<Book>> index, string key)
    {
        if (index.TryGetValue(key, out List<Book> results))
            return results.ToList();
        return new List<Book>();
    }

    public static string FormatCollectionName(BookCollection collection)
    {
        return collection == BookCollection.LoanedOut ? "Loaned Out" : collection.ToString();
    }

    private static string NormalizeCollectionInput(string input)
    {
        return input
            .Replace(" ", "")
            .Replace("-", "")
            .Trim()
            .ToLowerInvariant();
    }

    private static bool ReadYesNo(string prompt)
    {
        while (true)
        {
            Console.Write(prompt);
            string input = (Console.ReadLine() ?? "").Trim().ToLowerInvariant();

            if (input == "y" || input == "yes") return true;
            if (input == "n" || input == "no") return false;

            Console.WriteLine("Please enter y or n.");
        }
    }

    private static bool? ReadOptionalYesNo(string prompt)
    {
        while (true)
        {
            Console.Write(prompt);
            string input = (Console.ReadLine() ?? "").Trim().ToLowerInvariant();

            if (string.IsNullOrWhiteSpace(input)) return null;
            if (input == "y" || input == "yes") return true;
            if (input == "n" || input == "no") return false;

            Console.WriteLine("Please enter y, n, or press Enter to keep the current value.");
        }
    }

    private static int ReadPositiveNumber(string prompt)
    {
        while (true)
        {
            Console.Write(prompt);
            string input = (Console.ReadLine() ?? "").Trim();

            if (int.TryParse(input, out int number) && number > 0) return number;
            Console.WriteLine("Please enter a valid number greater than 0.");
        }
    }

    private static int? ReadOptionalPositiveNumber(string prompt)
    {
        while (true)
        {
            Console.Write(prompt);
            string input = (Console.ReadLine() ?? "").Trim();

            if (string.IsNullOrWhiteSpace(input)) return null;
            if (int.TryParse(input, out int number) && number > 0) return number;

            Console.WriteLine("Please enter a valid number greater than 0, or press Enter to keep the current value.");
        }
    }

    private static string ReadPhysicalOrDigital()
    {
        while (true)
        {
            Console.Write("Format (p = physical, d = digital): ");
            string input = (Console.ReadLine() ?? "").Trim().ToLowerInvariant();

            if (input == "p" || input == "physical") return "Physical";
            if (input == "d" || input == "digital") return "Digital";

            Console.WriteLine("Please enter p or d.");
        }
    }

    private static string ReadOptionalPhysicalOrDigital(string prompt)
    {
        while (true)
        {
            Console.Write(prompt);
            string input = (Console.ReadLine() ?? "").Trim().ToLowerInvariant();

            if (string.IsNullOrWhiteSpace(input)) return "";
            if (input == "p" || input == "physical") return "Physical";
            if (input == "d" || input == "digital") return "Digital";

            Console.WriteLine("Please enter p, d, or press Enter to keep the current value.");
        }
    }

    private static string ReadPhysicalType()
    {
        while (true)
        {
            Console.Write("Physical type (paperback/hardback): ");
            string input = (Console.ReadLine() ?? "").Trim().ToLowerInvariant();

            if (input == "paperback") return "Paperback";
            if (input == "hardback") return "Hardback";

            Console.WriteLine("Please enter paperback or hardback.");
        }
    }

    private static string ReadOptionalPhysicalType(string prompt)
    {
        while (true)
        {
            Console.Write(prompt);
            string input = (Console.ReadLine() ?? "").Trim().ToLowerInvariant();

            if (string.IsNullOrWhiteSpace(input)) return "";
            if (input == "paperback") return "Paperback";
            if (input == "hardback") return "Hardback";

            Console.WriteLine("Please enter paperback, hardback, or press Enter to keep the current value.");
        }
    }

    private static string ChooseOrEnterSeriesName()
    {
        var seriesNames = Library
            .Where(b => b.IsInSeries && !string.IsNullOrWhiteSpace(b.SeriesName))
            .Select(b => b.SeriesName)
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .OrderBy(name => name, StringComparer.OrdinalIgnoreCase)
            .ToList();

        if (seriesNames.Count > 0)
        {
            Console.WriteLine("Saved series names:");
            for (int i = 0; i < seriesNames.Count; i++)
                Console.WriteLine($"{i + 1}. {seriesNames[i]}");

            Console.Write("Choose a number or type a new series name: ");
            string input = (Console.ReadLine() ?? "").Trim();

            if (int.TryParse(input, out int number) && number >= 1 && number <= seriesNames.Count)
                return seriesNames[number - 1];

            return input;
        }

        Console.Write("Series name: ");
        return (Console.ReadLine() ?? "").Trim();
    }

    private static string ChooseOrKeepSeriesName()
    {
        var seriesNames = Library
            .Where(b => b.IsInSeries && !string.IsNullOrWhiteSpace(b.SeriesName))
            .Select(b => b.SeriesName)
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .OrderBy(name => name, StringComparer.OrdinalIgnoreCase)
            .ToList();

        if (seriesNames.Count > 0)
        {
            Console.WriteLine("Saved series names:");
            for (int i = 0; i < seriesNames.Count; i++)
                Console.WriteLine($"{i + 1}. {seriesNames[i]}");

            Console.Write("Choose a number, type a new series name, or press Enter to keep current: ");
            string input = (Console.ReadLine() ?? "").Trim();

            if (string.IsNullOrWhiteSpace(input)) return "";
            if (int.TryParse(input, out int number) && number >= 1 && number <= seriesNames.Count)
                return seriesNames[number - 1];

            return input;
        }

        Console.Write("Series name (press Enter to keep current): ");
        return (Console.ReadLine() ?? "").Trim();
    }

    private static string ChooseOrEnterDigitalType()
    {
        var digitalTypes = Library
            .Where(b => b.BookType == "Digital" && !string.IsNullOrWhiteSpace(b.DigitalType))
            .Select(b => b.DigitalType)
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .OrderBy(type => type, StringComparer.OrdinalIgnoreCase)
            .ToList();

        if (digitalTypes.Count > 0)
        {
            Console.WriteLine("Saved digital types:");
            for (int i = 0; i < digitalTypes.Count; i++)
                Console.WriteLine($"{i + 1}. {digitalTypes[i]}");

            Console.Write("Choose a number or type kindle/google: ");
            string input = (Console.ReadLine() ?? "").Trim();

            if (int.TryParse(input, out int number) && number >= 1 && number <= digitalTypes.Count)
                return digitalTypes[number - 1];

            input = input.ToLowerInvariant();
            if (input == "k" || input == "kindle") return "Kindle";
            if (input == "g" || input == "google") return "Google";

            return input;
        }

        while (true)
        {
            Console.Write("Digital type (k = kindle, g = google): ");
            string input = (Console.ReadLine() ?? "").Trim().ToLowerInvariant();

            if (input == "k" || input == "kindle") return "Kindle";
            if (input == "g" || input == "google") return "Google";

            Console.WriteLine("Please enter k or g.");
        }
    }

    private static string ChooseOrKeepDigitalType()
    {
        var digitalTypes = Library
            .Where(b => b.BookType == "Digital" && !string.IsNullOrWhiteSpace(b.DigitalType))
            .Select(b => b.DigitalType)
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .OrderBy(type => type, StringComparer.OrdinalIgnoreCase)
            .ToList();

        if (digitalTypes.Count > 0)
        {
            Console.WriteLine("Saved digital types:");
            for (int i = 0; i < digitalTypes.Count; i++)
                Console.WriteLine($"{i + 1}. {digitalTypes[i]}");

            Console.Write("Choose a number, type kindle/google, or press Enter to keep current: ");
            string input = (Console.ReadLine() ?? "").Trim();

            if (string.IsNullOrWhiteSpace(input)) return "";
            if (int.TryParse(input, out int number) && number >= 1 && number <= digitalTypes.Count)
                return digitalTypes[number - 1];

            input = input.ToLowerInvariant();
            if (input == "k" || input == "kindle") return "Kindle";
            if (input == "g" || input == "google") return "Google";

            return input;
        }

        Console.Write("Digital type (press Enter to keep current): ");
        return (Console.ReadLine() ?? "").Trim();
    }

    private static string FormatBookCompact(Book b, int index)
    {
        string fav = b.IsFavorite ? "[*] " : "";
        string status = b.Status;
        string series = b.IsInSeries && !string.IsNullOrWhiteSpace(b.SeriesName)
            ? $"{b.SeriesName} #{b.SeriesNumber}"
            : "-";
        string format = b.BookType == "Digital"
            ? $"Dig/{b.DigitalType}"
            : b.BookType == "Physical"
                ? $"Phys/{b.PhysicalType}"
                : "-";
        return $"{index + 1}. {fav}{b.Title} — {b.Author} | {status} | {series} | {format}";
    }

    private static void ViewBooks(List<Book> books, string heading, bool compact = false)
    {
        Console.Clear();
        Console.WriteLine($"=== {heading} ===");

        if (books.Count == 0)
        {
            Pause("No books found.");
            return;
        }

        for (int i = 0; i < books.Count; i++)
        {
            if (compact)
            {
                Console.WriteLine(FormatBookCompact(books[i], i));
            }
            else
            {
                Console.WriteLine(books[i].IsFavorite ? $"{i + 1}. [Favorite]" : $"{i + 1}.");
                Console.WriteLine(books[i]);
                Console.WriteLine();
            }
        }

        Pause();
    }

    private static void ViewUnread()
    {
        var unread = Library
            .Where(b => string.Equals(b.Status, "Unread", StringComparison.OrdinalIgnoreCase))
            .ToList();

        ViewBooks(unread, "Unread Books", compact: true);
    }

    private static void ViewReading()
    {
        var reading = Library
            .Where(b => string.Equals(b.Status, "Reading", StringComparison.OrdinalIgnoreCase))
            .ToList();

        ViewBooks(reading, "Currently Reading", compact: true);
    }

    private static void ViewRead()
    {
        var read = Library
            .Where(b => string.Equals(b.Status, "Read", StringComparison.OrdinalIgnoreCase))
            .ToList();

        ViewBooks(read, "Read Books", compact: true);
    }

    private static void ViewOwned()
    {
        var owned = Library
            .Where(b => b.Collections.Contains(BookCollection.Owned))
            .ToList();

        ViewBooks(owned, "Owned Books", compact: true);
    }

    private static void ViewFavoritesCompact()
    {
        var favs = Library
            .Where(b => b.IsFavorite)
            .ToList();

        ViewBooks(favs, "Favorite Books", compact: true);
    }

    private static void ViewFiltered()
    {
        while (true)
        {
            Console.Clear();
            Console.WriteLine("=== Filtered Views ===");
            Console.WriteLine("1. Unread");
            Console.WriteLine("2. Reading");
            Console.WriteLine("3. Read");
            Console.WriteLine("4. Owned");
            Console.WriteLine("5. Favorites");
            Console.WriteLine("6. Back");
            Console.Write("Choose a filter: ");

            string choice = Console.ReadLine() ?? "";

            switch (choice)
            {
                case "1":
                    ViewUnread();
                    break;
                case "2":
                    ViewReading();
                    break;
                case "3":
                    ViewRead();
                    break;
                case "4":
                    ViewOwned();
                    break;
                case "5":
                    ViewFavoritesCompact();
                    break;
                case "6":
                    return;
                default:
                    Pause("Invalid filter option.");
                    break;
            }
        }
    }

    private static void ShowBookList()
    {
        Console.WriteLine("=== Select a Book ===");
        for (int i = 0; i < Library.Count; i++)
            Console.WriteLine($"{i + 1}. {Library[i].Title} by {Library[i].Author}");
    }

    private static int ReadBookNumber()
    {
        string input = Console.ReadLine() ?? "";

        if (int.TryParse(input, out int number) && number >= 1 && number <= Library.Count)
            return number - 1;

        return -1;
    }

    private static bool HasBooks()
    {
        if (Library.Count == 0)
        {
            Pause("No books available.");
            return false;
        }
        return true;
    }

    private static void SaveLibrary(bool showMessage)
    {
        string json = JsonSerializer.Serialize(Library, JsonOptions);
        File.WriteAllText(FilePath, json);
        if (showMessage) Pause("Library saved to library.json");
    }

    private static void LoadLibrary()
    {
        if (!File.Exists(FilePath)) return;

        string json = File.ReadAllText(FilePath);
        var loadedBooks = JsonSerializer.Deserialize<List<Book>>(json, JsonOptions);
        if (loadedBooks != null) Library = loadedBooks;
    }

    private static void Pause(string message = "Press Enter to continue...")
    {
        Console.WriteLine();
        Console.WriteLine(message);
        Console.ReadLine();
    }
}