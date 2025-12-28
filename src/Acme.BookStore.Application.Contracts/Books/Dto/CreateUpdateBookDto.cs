using System;
using System.ComponentModel.DataAnnotations;

namespace Acme.BookStore.Books.Dto
{
    public class CreateUpdateBookDto
    {
        [Required]
        [StringLength(128)]
        public string Name { get; set; }
        
        public string Type { get; set; }
        
        [Required]
        public DateTime PublishDate { get; set; }
        
        [Required]
        public float Price { get; set; }
    }
}