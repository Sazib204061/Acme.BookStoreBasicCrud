using System;
using Volo.Abp.Domain.Entities.Auditing;

namespace Acme.BookStore.Entities
{
    public class Book : AuditedAggregateRoot<Guid>
    {
        public string Name { get; set; }
        
        public string Type { get; set; }
        
        public DateTime PublishDate { get; set; }
        
        public float Price { get; set; }

        public Book()
        {
        }

        public Book(Guid id, string name, string type, DateTime publishDate, float price)
        {
            Id = id;
            Name = name;
            Type = type;
            PublishDate = publishDate;
            Price = price;
        }
    }
}