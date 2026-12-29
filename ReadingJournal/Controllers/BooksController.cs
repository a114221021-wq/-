using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using ReadingJournal.Data;
using ReadingJournal.Models;

namespace ReadingJournal.Controllers
{
    public class BooksController : Controller
    {
        private readonly ApplicationDbContext _context;

        public BooksController(ApplicationDbContext context)
        {
            _context = context;
        }

        // 1. 書籍列表 (GET: /Books)
        public async Task<IActionResult> Index(string? searchString, string? category)
        {
            var books = _context.Books.Include(b => b.Comments).AsQueryable();

            if (!string.IsNullOrEmpty(searchString))
            {
                books = books.Where(b => b.Title.Contains(searchString) || b.Author.Contains(searchString));
            }
            if (!string.IsNullOrEmpty(category))
            {
                books = books.Where(b => b.Category == category);
            }

            ViewBag.Categories = await _context.Books.Select(b => b.Category).Distinct().ToListAsync();
            return View(await books.OrderByDescending(b => b.CreatedAt).ToListAsync());
        }

        // 2. 書籍詳情與留言 (GET: /Books/Details/5)
        public async Task<IActionResult> Details(int? id)
        {
            if (id == null) return NotFound();

            var book = await _context.Books
                .Include(b => b.Comments)
                .FirstOrDefaultAsync(m => m.Id == id);

            if (book == null) return NotFound();
            ViewBag.RecommendedBooks = await GetRecommendedBooksAsync(book, 3);
            return View(book);
        }

        // 3. 新增書籍畫面 (需要登入)
        [Authorize]
        public IActionResult Create()
        {
            return View();
        }

        // 4. 送出新增書籍 (POST: /Books/Create)
        [HttpPost]
        [Authorize]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create([Bind("Title,Author,Category,Rating,Review")] Book book)
        {
            if (ModelState.IsValid)
            {
                book.CreatedAt = DateTime.Now;
                _context.Add(book);
                await _context.SaveChangesAsync();
                return RedirectToAction(nameof(Index));
            }
            return View(book);
        }

        // 5. 編輯書籍畫面 (需要登入)
        [Authorize]
        public async Task<IActionResult> Edit(int? id)
        {
            if (id == null) return NotFound();
            var book = await _context.Books.FindAsync(id);
            if (book == null) return NotFound();
            return View(book);
        }

        // 6. 送出編輯書籍 (POST: /Books/Edit/5)
        [HttpPost]
        [Authorize]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, [Bind("Id,Title,Author,Category,Rating,Review")] Book book)
        {
            if (id != book.Id) return NotFound();

            if (ModelState.IsValid)
            {
                var existing = await _context.Books.FindAsync(id);
                if (existing == null) return NotFound();

                existing.Title = book.Title;
                existing.Author = book.Author;
                existing.Category = book.Category;
                existing.Rating = book.Rating;
                existing.Review = book.Review;

                await _context.SaveChangesAsync();
                return RedirectToAction(nameof(Index));
            }
            return View(book);
        }

        // 7. 刪除書籍 (POST: /Books/Delete/5)
        [HttpPost]
        [Authorize]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Delete(int id)
        {
            var book = await _context.Books.FindAsync(id);
            if (book != null)
            {
                _context.Books.Remove(book);
                await _context.SaveChangesAsync();
            }
            return RedirectToAction(nameof(Index));
        }

        // 8. 新增留言 (POST: /Books/AddComment) (需要登入)
        [HttpPost]
        [Authorize]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> AddComment(int bookId, string content, string? authorName)
        {
            if (!string.IsNullOrWhiteSpace(content))
            {
                var comment = new Comment
                {
                    BookId = bookId,
                    Content = content,
                    AuthorName = string.IsNullOrWhiteSpace(authorName) ? (User.Identity?.Name ?? "匿名讀者") : authorName,
                    CreatedAt = DateTime.Now
                };
                _context.Comments.Add(comment);
                await _context.SaveChangesAsync();
            }
            return RedirectToAction(nameof(Details), new { id = bookId });
        }
        private async Task<List<Book>> GetRecommendedBooksAsync(Book currentBook, int count = 3)
{
    // 1. 先找同類別、排除自己、依評分與留言數排序
    var recommended = await _context.Books
        .Include(b => b.Comments)
        .Where(b => b.Id != currentBook.Id && b.Category == currentBook.Category)
        .OrderByDescending(b => b.Rating)
        .ThenByDescending(b => b.Comments.Count)
        .Take(count)
        .ToListAsync();

    // 2. 如果同類別不夠 3 本，用全站高分書補滿（冷啟動防呆）
    if (recommended.Count < count)
    {
        var excludeIds = recommended.Select(b => b.Id).Append(currentBook.Id).ToList();
        var fallback = await _context.Books
            .Include(b => b.Comments)
            .Where(b => !excludeIds.Contains(b.Id))
            .OrderByDescending(b => b.Rating)
            .ThenByDescending(b => b.Comments.Count)
            .Take(count - recommended.Count)
            .ToListAsync();

        recommended.AddRange(fallback);
    }

    return recommended;
}
    }
}
