using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;

namespace LibraryApp
{
    // 1 студент
    // Роль определяет доступ к выдаче и отчётам
    public enum Role
    {
        Librarian,
        Reader
    }

    // Автор книги для справочника
    public class Author
    {
        public int Id { get; set; }
        public string Name { get; set; } = "";
    }

    // Жанр книги для справочника и фильтрации
    public class Genre
    {
        public int Id { get; set; }
        public string Name { get; set; } = "";
    }

    // Карточка книги: общий фонд и остаток на полке
    public class Book
    {
        public int Id { get; set; }
        public string Isbn { get; set; } = "";
        public string Title { get; set; } = "";
        public int Year { get; set; }
        public int TotalCopies { get; set; }
        public int AvailableCopies { get; set; }

        // У книги может быть несколько авторов и жанров
        public List<Author> Authors { get; set; } = new List<Author>();
        public List<Genre> Genres { get; set; } = new List<Genre>();
    }

    // Анкета читателя библиотеки
    public class Reader
    {
        public int Id { get; set; }
        public string FullName { get; set; } = "";
        public string Phone { get; set; } = "";
        public string Email { get; set; } = "";
        public DateTime RegistrationDate { get; set; }
    }

    // Факт выдачи; пока ReturnDate == null, книга на руках
    public class Loan
    {
        public int Id { get; set; }
        public Book Book { get; set; }
        public Reader Reader { get; set; }
        public DateTime IssueDate { get; set; }
        public DateTime DueDate { get; set; }
        public DateTime? ReturnDate { get; set; }
    }

    // Учётная запись для входа в систему
    public class User
    {
        public int Id { get; set; }
        public string Name { get; set; } = "";
        public Role Role { get; set; }

        // Для читателя хранит связь с его анкетой
        public int? ReaderId { get; set; }
    }

    // Строка отчёта по популярным книгам
    public class PopularBookInfo
    {
        public Book Book { get; set; }
        public int IssueCount { get; set; }
    }

    // Строка отчёта по должникам
    public class DebtorInfo
    {
        public Reader Reader { get; set; }
        public string BookTitle { get; set; } = "";
        public DateTime DueDate { get; set; }
        public int OverdueDays { get; set; }
    }

    public class LibraryService
    {
        // Хранилище в памяти вместо БД
        private readonly List<Author> _authors = new List<Author>();
        private readonly List<Genre> _genres = new List<Genre>();
        private readonly List<Book> _books = new List<Book>();
        private readonly List<Reader> _readers = new List<Reader>();
        private readonly List<Loan> _loans = new List<Loan>();

        // Счётчики автоинкремента Id
        private int _authorId;
        private int _genreId;
        private int _bookId;
        private int _readerId;
        private int _loanId;

        // Добавление автора в справочник
        public Author AddAuthor(string name)
        {
            var author = new Author
            {
                Id = ++_authorId,
                Name = name
            };

            _authors.Add(author);
            return author;
        }

        // Добавление жанра в справочник
        public Genre AddGenre(string name)
        {
            var genre = new Genre
            {
                Id = ++_genreId,
                Name = name
            };

            _genres.Add(genre);
            return genre;
        }

        // Регистрация нового читателя
        public Reader AddReader(string fullName, string phone, string email, DateTime registrationDate)
        {
            var reader = new Reader
            {
                Id = ++_readerId,
                FullName = fullName,
                Phone = phone,
                Email = email,
                RegistrationDate = registrationDate
            };

            _readers.Add(reader);
            return reader;
        }

        // На старте все экземпляры считаются доступными
        public Book AddBook(
            string isbn,
            string title,
            int year,
            int copies,
            List<Author> authors,
            List<Genre> genres)
        {
            if (copies < 0)
                throw new ArgumentException("Количество экземпляров не может быть отрицательным.");

            var book = new Book
            {
                Id = ++_bookId,
                Isbn = isbn,
                Title = title,
                Year = year,
                TotalCopies = copies,
                AvailableCopies = copies,
                Authors = authors,
                Genres = genres
            };

            _books.Add(book);
            return book;
        }
        // 2 студент
        // Обычная выдача сегодняшней датой
        public Loan IssueBook(int bookId, int readerId, User user)
        {
            return IssueBook(bookId, readerId, user, DateTime.Today);
        }

        // Перегрузка с датой нужна для проверки просрочек и отчётов
        public Loan IssueBook(int bookId, int readerId, User user, DateTime issueDate)
        {
            EnsureLibrarian(user);

            // Ищем книгу и читателя по Id
            var book = _books.FirstOrDefault(b => b.Id == bookId);
            var reader = _readers.FirstOrDefault(r => r.Id == readerId);

            if (book == null)
                throw new ArgumentException("Книга не найдена.");

            if (reader == null)
                throw new ArgumentException("Читатель не найден.");

            // Не выдаём при нулевом остатке или долге у читателя
            if (book.AvailableCopies <= 0)
                throw new InvalidOperationException("Нет свободных экземпляров.");

            if (HasOverdueLoans(readerId))
                throw new InvalidOperationException("Читателю нельзя выдать книгу: есть просроченные книги.");

            var loan = new Loan
            {
                Id = ++_loanId,
                Book = book,
                Reader = reader,
                IssueDate = issueDate.Date,
                DueDate = issueDate.Date.AddDays(14) // базовый срок — 14 дней
            };

            // Фиксируем выдачу и списываем один экземпляр с полки
            _loans.Add(loan);
            book.AvailableCopies--;

            return loan;
        }

        // Закрываем активную выдачу и возвращаем экземпляр в доступные
        public void ReturnBook(int loanId, User user)
        {
            EnsureLibrarian(user);

            // Берём только незакрытую выдачу
            var loan = _loans.FirstOrDefault(l => l.Id == loanId && l.ReturnDate == null);

            if (loan == null)
                throw new ArgumentException("Активная выдача не найдена.");

            loan.ReturnDate = DateTime.Today;
            loan.Book.AvailableCopies++;

            // Не даём свободным экземплярам превысить фонд
            if (loan.Book.AvailableCopies > loan.Book.TotalCopies)
                loan.Book.AvailableCopies = loan.Book.TotalCopies;
        }

        // Продление сдвигает срок на 14 дней, если просрочки ещё нет
        public void RenewLoan(int loanId, User user)
        {
            EnsureLibrarian(user);

            var loan = _loans.FirstOrDefault(l => l.Id == loanId && l.ReturnDate == null);

            if (loan == null)
                throw new ArgumentException("Активная выдача не найдена.");

            // Должнику срок не продлеваем, книгу нужно вернуть
            if (loan.DueDate.Date < DateTime.Today)
                throw new InvalidOperationException("Нельзя продлить просроченную книгу.");

            loan.DueDate = loan.DueDate.AddDays(14);
        }

        // Поиск по каталогу с необязательными фильтрами и сортировкой
        public List<Book> SearchBooks(
            string title = null,
            string author = null,
            string genre = null,
            string isbn = null,
            string sortBy = "title")
        {
            IEnumerable<Book> query = _books;

            // Фильтры накладываются по очереди, если поле заполнено
            if (!string.IsNullOrWhiteSpace(title))
                query = query.Where(b => Contains(b.Title, title));

            if (!string.IsNullOrWhiteSpace(author))
                query = query.Where(b => b.Authors.Any(a => Contains(a.Name, author)));

            if (!string.IsNullOrWhiteSpace(genre))
                query = query.Where(b => b.Genres.Any(g => Contains(g.Name, genre)));

            // ISBN сравниваем целиком, а не по подстроке
            if (!string.IsNullOrWhiteSpace(isbn))
                query = query.Where(b => string.Equals(b.Isbn, isbn.Trim(), StringComparison.OrdinalIgnoreCase));

            // По умолчанию сортируем по названию
            if (sortBy == "year")
                query = query.OrderBy(b => b.Year);
            else
                query = query.OrderBy(b => b.Title);

            return query.ToList();
        }

        // Список выдач зависит от роли пользователя
        public List<Loan> GetLoans(User user)
        {
            if (user == null)
                return new List<Loan>();

            // Библиотекарь видит весь журнал выдач
            if (user.Role == Role.Librarian)
                return _loans.ToList();

            // Читатель видит только свои записи
            return _loans
                .Where(l => l.Reader.Id == user.ReaderId)
                .ToList();
        }

        // Невозвращённые книги за период, первыми — с ближайшим сроком
        public List<Loan> GetBooksOnHands(DateTime from, DateTime to, User user)
        {
            EnsureLibrarian(user);

            return _loans
                .Where(l => l.ReturnDate == null && InPeriod(l.IssueDate, from, to))
                .OrderBy(l => l.DueDate)
                .ToList();
        }

        // Группируем выдачи по книге и берём до 10 самых частых
        public List<PopularBookInfo> GetTopPopularBooks(DateTime from, DateTime to, User user)
        {
            EnsureLibrarian(user);

            return _loans
                .Where(l => InPeriod(l.IssueDate, from, to))
                .GroupBy(l => l.Book.Id)
                .Select(g => new PopularBookInfo
                {
                    Book = g.First().Book,
                    IssueCount = g.Count()
                })
                .OrderByDescending(x => x.IssueCount)
                .Take(10)
                .ToList();
        }

        // Просроченные выдачи, отсортированные по убыванию долга
        public List<DebtorInfo> GetDebtors(DateTime from, DateTime to, User user)
        {
            EnsureLibrarian(user);

            return _loans
                .Where(l =>
                    l.ReturnDate == null &&
                    l.DueDate.Date < DateTime.Today &&
                    InPeriod(l.IssueDate, from, to))
                .Select(l => new DebtorInfo
                {
                    Reader = l.Reader,
                    BookTitle = l.Book.Title,
                    DueDate = l.DueDate,
                    OverdueDays = GetOverdueDays(l)
                })
                .OrderByDescending(d => d.OverdueDays)
                .ToList();
        }

        // Сколько просроченных книг сейчас у читателя
        public int GetOverdueCount(int readerId)
        {
            return _loans.Count(l =>
                l.Reader.Id == readerId &&
                l.ReturnDate == null &&
                l.DueDate.Date < DateTime.Today);
        }

        // Быстрая проверка блокировки новых выдач
        public bool HasOverdueLoans(int readerId)
        {
            return GetOverdueCount(readerId) > 0;
        }

        // Сравниваем только даты, чтобы время суток не искажало дни
        public int GetOverdueDays(Loan loan)
        {
            if (loan.ReturnDate == null && loan.DueDate.Date < DateTime.Today)
                return (DateTime.Today - loan.DueDate.Date).Days;

            return 0;
        }

        // Проверка прав перед операциями библиотекаря
        private static void EnsureLibrarian(User user)
        {
            if (user == null || user.Role != Role.Librarian)
                throw new InvalidOperationException("Действие доступно только библиотекарю.");
        }

        // Границы периода включительно, без учёта времени
        private static bool InPeriod(DateTime date, DateTime from, DateTime to)
        {
            return date.Date >= from.Date && date.Date <= to.Date;
        }

        // Поиск подстроки без учёта регистра
        private static bool Contains(string source, string value)
        {
            if (string.IsNullOrWhiteSpace(source) || string.IsNullOrWhiteSpace(value))
                return false;

            return source.IndexOf(value, StringComparison.OrdinalIgnoreCase) >= 0;
        }
    }
    // 3 студент
    class Program
    {
        static void Main()
        {
            // Чтобы русский ввод и вывод не ломались в консоли
            Console.InputEncoding = Encoding.UTF8;
            Console.OutputEncoding = Encoding.UTF8;

            var library = new LibraryService();

            // Тестовые данные, чтобы каталог и отчёты не были пустыми
            var pushkin = library.AddAuthor("Александр Пушкин");
            var lermontov = library.AddAuthor("Михаил Лермонтов");
            var classic = library.AddGenre("Классика");
            var novel = library.AddGenre("Роман");

            var onegin = library.AddBook("978-5-0001", "Евгений Онегин", 1833, 2,
                new List<Author> { pushkin }, new List<Genre> { classic, novel });
            var hero = library.AddBook("978-5-0002", "Герой нашего времени", 1840, 2,
                new List<Author> { lermontov }, new List<Genre> { classic, novel });
            var capitansDaughter = library.AddBook("978-5-0003", "Капитанская дочка", 1836, 1,
                new List<Author> { pushkin }, new List<Genre> { classic });

            var reader1 = library.AddReader("Иванов Иван Иванович", "+375291111111", "ivanov@mail.ru", DateTime.Today);
            var reader2 = library.AddReader("Петрова Анна Сергеевна", "+375292222222", "petrova@mail.ru", DateTime.Today);

            // Готовые профили для проверки прав разных ролей
            var librarian = new User { Id = 1, Name = "Библиотекарь Ольга", Role = Role.Librarian };
            var readerUser = new User { Id = 2, Name = "Читатель Иван", Role = Role.Reader, ReaderId = reader1.Id };

            // Стартовые выдачи, первая с просрочкой для проверки отчётов
            library.IssueBook(onegin.Id, reader1.Id, librarian, DateTime.Today.AddDays(-20));
            library.IssueBook(hero.Id, reader2.Id, librarian);
            library.IssueBook(capitansDaughter.Id, reader2.Id, librarian);

            User currentUser = librarian;

            // Главный цикл меню до выбора выхода
            while (true)
            {
                Console.Clear();
                Console.WriteLine($"Текущий пользователь: {currentUser.Name} ({currentUser.Role})");
                Console.WriteLine("1 - Поиск книг");
                Console.WriteLine("2 - Выдать книгу");
                Console.WriteLine("3 - Продлить выдачу");
                Console.WriteLine("4 - Вернуть книгу");
                Console.WriteLine("5 - Показать выдачи");
                Console.WriteLine("6 - Отчёты");
                Console.WriteLine("7 - Сменить роль (Библиотекарь / Читатель)");
                Console.WriteLine("0 - Выход");
                Console.Write("Выбор: ");

                var choice = (Console.ReadLine() ?? "").Trim();
                if (choice == "0")
                    break;

                // Роль переключаем без паузы, сразу перерисовываем меню
                if (choice == "7")
                {
                    currentUser = currentUser.Role == Role.Librarian ? readerUser : librarian;
                    continue;
                }

                // Отдельный экран для результата выбранного пункта
                Console.Clear();

                // Период отчётов по умолчанию — последние 30 дней
                var from = DateTime.Today.AddDays(-30);
                var to = DateTime.Today;

                if (choice == "1")
                {
                    Console.Write("Название (Enter - пропустить): ");
                    var title = Console.ReadLine();
                    Console.Write("Жанр (Enter - пропустить): ");
                    var genre = Console.ReadLine();
                    PrintBooks(library.SearchBooks(title: title, genre: genre));
                }
                else if (choice == "2")
                {
                    var bookId = ReadInt("Id книги (1-3): ");
                    var readerId = ReadInt("Id читателя (1-2): ");
                    Try(() =>
                    {
                        var loan = library.IssueBook(bookId, readerId, currentUser);
                        Console.WriteLine($"Оформлена выдача №{loan.Id}.");
                    });
                }
                else if (choice == "3")
                {
                    var loanId = ReadInt("Id выдачи: ");
                    Try(() =>
                    {
                        library.RenewLoan(loanId, currentUser);
                        Console.WriteLine($"Выдача №{loanId} продлена.");
                    });
                }
                else if (choice == "4")
                {
                    var loanId = ReadInt("Id выдачи: ");
                    Try(() =>
                    {
                        library.ReturnBook(loanId, currentUser);
                        Console.WriteLine($"Выдача №{loanId} возвращена.");
                    });
                }
                else if (choice == "5")
                {
                    PrintLoans(library.GetLoans(currentUser));
                }
                else if (choice == "6")
                {
                    // Отчёты доступны только библиотекарю, поэтому оборачиваем в Try
                    Try(() =>
                    {
                        Console.WriteLine("На руках:");
                        PrintLoans(library.GetBooksOnHands(from, to, currentUser));
                        Console.WriteLine("\nТоп-10 книг:");
                        PrintTop(library.GetTopPopularBooks(from, to, currentUser));
                        Console.WriteLine("\nДолжники:");
                        PrintDebtors(library.GetDebtors(from, to, currentUser));
                    });
                }
                else
                {
                    Console.WriteLine("Нет такого пункта.");
                }

                // Ждём Enter перед возвратом в меню
                Console.Write("\nНажмите Enter, чтобы вернуться в меню...");
                Console.ReadLine();
            }
        }

        // Повторяем ввод, пока не придёт целое число
        static int ReadInt(string prompt)
        {
            while (true)
            {
                Console.Write(prompt);
                if (int.TryParse(Console.ReadLine(), out int value))
                    return value;

                Console.WriteLine("Введите целое число.");
            }
        }

        // Перехват бизнес-ошибок, чтобы программа не падала
        static void Try(Action action)
        {
            try
            {
                action();
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Ошибка: {ex.Message}");
            }
        }

        // Вывод карточек книг из каталога
        static void PrintBooks(IEnumerable<Book> books)
        {
            foreach (var book in books)
            {
                var authors = string.Join(", ", book.Authors.Select(a => a.Name));
                var genres = string.Join(", ", book.Genres.Select(g => g.Name));
                Console.WriteLine(
                    $"[{book.Id}] {book.Title} | ISBN: {book.Isbn} | {book.Year} | {authors} | {genres} | доступно: {book.AvailableCopies}/{book.TotalCopies}");
            }
        }

        // Вывод выдач со статусом и числом дней просрочки
        static void PrintLoans(IEnumerable<Loan> loans)
        {
            foreach (var loan in loans)
            {
                var status = loan.ReturnDate == null
                    ? "на руках"
                    : $"возвращена {loan.ReturnDate.Value:dd.MM.yyyy}";

                var overdue = loan.ReturnDate == null && loan.DueDate.Date < DateTime.Today
                    ? $" | просрочка: {(DateTime.Today - loan.DueDate.Date).Days} дн."
                    : "";

                Console.WriteLine(
                    $"№{loan.Id}: {loan.Book.Title} | {loan.Reader.FullName} | выдана {loan.IssueDate:dd.MM.yyyy} | вернуть {loan.DueDate:dd.MM.yyyy} | {status}{overdue}");
            }
        }

        // Вывод рейтинга популярных книг с нумерацией мест
        static void PrintTop(IEnumerable<PopularBookInfo> items)
        {
            var place = 1;
            foreach (var item in items)
            {
                Console.WriteLine($"{place}. {item.Book.Title} | выдач: {item.IssueCount}");
                place++;
            }
        }

        // Вывод списка должников и контактов
        static void PrintDebtors(IEnumerable<DebtorInfo> items)
        {
            foreach (var item in items)
            {
                Console.WriteLine(
                    $"{item.Reader.FullName} | {item.Reader.Phone} | {item.BookTitle} | срок: {item.DueDate:dd.MM.yyyy} | просрочка: {item.OverdueDays} дн.");
            }
        }
    }
}
