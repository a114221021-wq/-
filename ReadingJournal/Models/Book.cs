using System.ComponentModel.DataAnnotations;

namespace ReadingJournal.Models
{
    public class Book
    {
        public int Id { get; set; }

        [Required(ErrorMessage = "請輸入書名")]
        [StringLength(100)]
        public string Title { get; set; } = string.Empty;

        [Required(ErrorMessage = "請輸入作者")]
        [StringLength(60)]
        public string Author { get; set; } = string.Empty;

        [StringLength(30)]
        public string Category { get; set; } = "未分類";

        [Range(1, 5, ErrorMessage = "評分必須在 1 到 5 之間")]
        public int Rating { get; set; } = 3;

        [StringLength(1000)]
        public string? Review { get; set; }

        public DateTime CreatedAt { get; set; } = DateTime.Now;

        public ICollection<Comment> Comments { get; set; } = new List<Comment>();
    }
}