import { Component, OnInit } from '@angular/core';
import { ConfirmationService, Confirmation } from '@abp/ng.theme.shared';
import { Observable } from 'rxjs';
import { map } from 'rxjs/operators';
import { CommonModule } from '@angular/common';
import { RouterModule } from '@angular/router';
import { BookDto } from 'src/app/proxy/books/dto';
import { BookService } from 'src/app/proxy/books';

@Component({
  selector: 'app-book-list',
  templateUrl: './book-list.component.html',
  styleUrls: ['./book-list.component.scss'],
  standalone: true,
  imports: [CommonModule, RouterModule]
})
export class BookListComponent implements OnInit {
  books$: Observable<BookDto[]>;
  books: BookDto[] = [];
  skipCount: number = 0;
  maxResultCount: number = 100;

  constructor(
    private bookService: BookService,
    private confirmation: ConfirmationService
  ) { }

  ngOnInit(): void {
    this.getList();
  }

  getList(): void {
    this.books$ = this.bookService.getList({
      skipCount: this.skipCount,
      maxResultCount: this.maxResultCount
    }).pipe(
      map(response => response.items)
    );
    this.books$.subscribe(result => {
      this.books = result;
    });
  }

  delete(id: string): void {
    this.confirmation.warn('::AreYouSureToDelete', '::AreYouSure').subscribe((status) => {
      if (status === Confirmation.Status.confirm) {
        this.bookService.delete(id).subscribe(() => {
          this.getList();
        });
      }
    });
  }
}