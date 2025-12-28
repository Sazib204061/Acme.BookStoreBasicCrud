using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Volo.Abp.Application.Dtos;
using Volo.Abp.Application.Services;
using Volo.Abp.Domain.Repositories;
using Acme.BookStore.Entities;
using Acme.BookStore.Books.Dto;
using Acme.BookStore;

namespace Acme.BookStore.Books
{
    public class BookAppService : ApplicationService, IBookAppService
    {
        private readonly IRepository<Book, Guid> _bookRepository;

        public BookAppService(IRepository<Book, Guid> bookRepository)
        {
            _bookRepository = bookRepository;
        }

        public async Task<PagedResultDto<BookDto>> GetListAsync(GetBooksInput input)
        {
            var books = await _bookRepository.GetListAsync();
            
            if (!string.IsNullOrEmpty(input.Filter))
            {
                books = books.Where(x => x.Name.Contains(input.Filter) || 
                                         x.Type.Contains(input.Filter)).ToList();
            }

            var totalCount = books.Count;
            var items = books.Skip(input.SkipCount).Take(input.MaxResultCount).ToList();

            var bookDtos = items.Select(x => x.MapToDto()).ToList();

            return new PagedResultDto<BookDto>(
                totalCount,
                bookDtos
            );
        }

        public async Task<BookDto> GetAsync(Guid id)
        {
            var book = await _bookRepository.GetAsync(id);
            return book.MapToDto();
        }

        public async Task<BookDto> CreateAsync(CreateUpdateBookDto input)
        {
            var book = new Book(
                GuidGenerator.Create(),
                input.Name,
                input.Type,
                input.PublishDate,
                input.Price
            );

            var createdBook = await _bookRepository.InsertAsync(book);
            return createdBook.MapToDto();
        }

        public async Task<BookDto> UpdateAsync(Guid id, CreateUpdateBookDto input)
        {
            var book = await _bookRepository.GetAsync(id);

            book.Name = input.Name;
            book.Type = input.Type;
            book.PublishDate = input.PublishDate;
            book.Price = input.Price;

            var updatedBook = await _bookRepository.UpdateAsync(book);
            return updatedBook.MapToDto();
        }

        public async Task DeleteAsync(Guid id)
        {
            await _bookRepository.DeleteAsync(id);
        }
    }
}