using System;
using Volo.Abp.Application.Dtos;

namespace Acme.BookStore.Books.Dto
{
    public class BookDto : AuditedEntityDto<Guid>
    {
        public string Name { get; set; }
        
        public string Type { get; set; }
        
        public DateTime PublishDate { get; set; }
        
        public float Price { get; set; }
    }
}