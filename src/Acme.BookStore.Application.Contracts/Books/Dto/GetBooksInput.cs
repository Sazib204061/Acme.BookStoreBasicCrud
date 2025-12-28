using Volo.Abp.Application.Dtos;

namespace Acme.BookStore.Books.Dto
{
    public class GetBooksInput : PagedAndSortedResultRequestDto
    {
        public string? Filter { get; set; }
    }
}