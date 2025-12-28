import type { AuditedEntityDto, PagedAndSortedResultRequestDto } from '@abp/ng.core';

export interface BookDto extends AuditedEntityDto<string> {
  name?: string;
  type?: string;
  publishDate?: string;
  price: number;
}

export interface CreateUpdateBookDto {
  name: string;
  type?: string;
  publishDate: string;
  price: number;
}

export interface GetBooksInput extends PagedAndSortedResultRequestDto {
  filter?: string;
}
