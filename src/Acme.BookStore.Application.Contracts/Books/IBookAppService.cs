using System;
using System.Threading.Tasks;
using Volo.Abp.Application.Dtos;
using Volo.Abp.Application.Services;
using Acme.BookStore.Books.Dto;

namespace Acme.BookStore.Books
{
    public interface IBookAppService : IApplicationService
    {
        Task<PagedResultDto<BookDto>> GetListAsync(GetBooksInput input);

        Task<BookDto> GetAsync(Guid id);

        Task<BookDto> CreateAsync(CreateUpdateBookDto input);

        Task<BookDto> UpdateAsync(Guid id, CreateUpdateBookDto input);

        Task DeleteAsync(Guid id);
    }
}