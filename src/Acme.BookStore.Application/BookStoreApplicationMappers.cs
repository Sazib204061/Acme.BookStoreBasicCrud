using Acme.BookStore.Entities;
using Acme.BookStore.Books.Dto;
using Riok.Mapperly.Abstractions;
using Volo.Abp.Mapperly;

namespace Acme.BookStore;

[Mapper]
public static partial class BookStoreApplicationMappers
{
    public static partial BookDto MapToDto(this Book book);
    public static partial Book MapToEntity(this BookDto bookDto);
    public static partial Book MapToEntity(this CreateUpdateBookDto createUpdateBookDto);
}
