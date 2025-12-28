import { Component, OnInit } from '@angular/core';
import { FormBuilder, FormGroup, Validators, ReactiveFormsModule } from '@angular/forms';
import { Router, ActivatedRoute } from '@angular/router';
import { CommonModule } from '@angular/common';
import { RouterModule } from '@angular/router';
import { BookService } from 'src/app/proxy/books';
import { BookDto, CreateUpdateBookDto } from 'src/app/proxy/books/dto/models';

@Component({
  selector: 'app-book-edit',
  templateUrl: './book-edit.component.html',
  styleUrls: ['./book-edit.component.scss'],
  standalone: true,
  imports: [CommonModule, ReactiveFormsModule, RouterModule]
})
export class BookEditComponent implements OnInit {
  form: FormGroup;
  book: BookDto;
  id: string;

  constructor(
    private fb: FormBuilder,
    private bookService: BookService,
    private router: Router,
    private activatedRoute: ActivatedRoute
  ) {
    this.id = this.activatedRoute.snapshot.paramMap.get('id') || '';
    this.form = this.fb.group({
      name: ['', Validators.required],
      type: [''],
      publishDate: ['', Validators.required],
      price: [0, [Validators.required, Validators.min(0)]]
    });
  }

  ngOnInit(): void {
    this.getBook();
  }

  getBook(): void {
    this.bookService.get(this.id).subscribe(result => {
      this.book = result;
      this.form.patchValue({
        name: this.book.name,
        type: this.book.type,
        publishDate: new Date(this.book.publishDate).toISOString().split('T')[0],
        price: this.book.price
      });
    });
  }

  save(): void {
    if (this.form.invalid) {
      return;
    }

    const updateData: CreateUpdateBookDto = this.form.value;
    this.bookService.update(this.id, updateData).subscribe(() => {
      this.router.navigate(['/books']);
    });
  }
}