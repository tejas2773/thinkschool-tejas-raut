import { HttpErrorResponse } from '@angular/common/http';
import { Component, OnInit, computed, effect, inject, signal } from '@angular/core';
import { Quote } from './quote';
import { QuotesService } from './quotes.service';

type LoadStatus = 'loading' | 'success' | 'invalid' | 'error';

@Component({
  selector: 'app-root',
  imports: [],
  templateUrl: './app.html',
  styleUrl: './app.css',
})
export class App implements OnInit {
  private readonly quotesService = inject(QuotesService);

  // Primary signals
  protected readonly quotes = signal<Quote[]>([]);  // all quotes fetched from the service
  protected readonly searchTerm = signal('');       // current search term input by the user

  protected readonly status = signal<LoadStatus>('loading');

  // Derived from both quotes and searchTerm: case-insensitive match on text only.
  protected readonly filteredQuotes = computed(() => {
    const term = this.searchTerm().trim().toLowerCase();  // input search term
    const all = this.quotes();                            // all available quotes

    if (term === '') {
      return all; 
    }

    return all.filter((quote) => quote.text.toLowerCase().includes(term));
  });

  // Side effect only: logs the matching count whenever the filtered result changes.
  private readonly logMatchCount = effect(() => {
    console.log(`Matching quotes: ${this.filteredQuotes().length}`);
  });

  ngOnInit(): void {
    this.quotesService.getQuotes(1, 10).subscribe({
      next: (quotes) => {
        this.quotes.set(quotes);
        this.status.set('success');
      },
      error: (err: HttpErrorResponse) => {
        // 400 = the API rejected page/size; anything else is a general failure.
        this.status.set(err.status === 400 ? 'invalid' : 'error');
      },
    });
  }

  protected onSearch(event: Event): void {
    this.searchTerm.set((event.target as HTMLInputElement).value);
  }
}
