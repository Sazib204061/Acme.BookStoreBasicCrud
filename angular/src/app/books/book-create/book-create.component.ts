import { Component } from '@angular/core';
import { FormBuilder, FormGroup, Validators, ReactiveFormsModule } from '@angular/forms';
import { Router } from '@angular/router';
import { CommonModule } from '@angular/common';
import { RouterModule } from '@angular/router';
import { BookService } from 'src/app/proxy/books/book.service';
import { CreateUpdateBookDto } from 'src/app/proxy/books/dto/models';

@Component({
  selector: 'app-book-create',
  templateUrl: './book-create.component.html',
  styleUrls: ['./book-create.component.scss'],
  standalone: true,
  imports: [CommonModule, ReactiveFormsModule, RouterModule]
})
export class BookCreateComponent {
  form: FormGroup;
  book = {} as CreateUpdateBookDto;

  constructor(
    private fb: FormBuilder,
    private bookService: BookService,
    private router: Router
  ) {
    this.form = this.fb.group({
      name: ['', Validators.required],
      type: [''],
      publishDate: ['', Validators.required],
      price: [0, [Validators.required, Validators.min(0)]]
    });
  }

  save(): void {
    if (this.form.invalid) {
      return;
    }

    this.book = this.form.value;
    this.bookService.create(this.book).subscribe(() => {
      this.router.navigate(['/books']);
    });
  }
}