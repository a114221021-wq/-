using System.ComponentModel.DataAnnotations;

namespace ReadingJournal.Models
{
    public class Comment
    {
        public int Id { get; set; }

        [Required(ErrorMessage = "請輸入留言內容")]
        [StringLength(500)]
        public string Content { get; set; } = string.Empty;

        [StringLength(50)]
        public string AuthorName { get; set; } = "匿名讀者";

        public DateTime CreatedAt { get; set; } = DateTime.Now;

        // 外鍵 (Foreign Key) 關聯到 Books 資料表
        public int BookId { get; set; }
        public Book? Book { get; set; }
    }
}