# Day 13 · Piece 1 — Original agent output

The following code is preserved as Claude generated it before the HTTP 400 fix. Claude supplied only the edited excerpt of `angular.json`.

## src/main.ts (CLI-generated, unchanged)

```ts
import { bootstrapApplication } from '@angular/platform-browser';
import { appConfig } from './app/app.config';
import { App } from './app/app';

bootstrapApplication(App, appConfig)
  .catch((err) => console.error(err));
```

## src/app/app.config.ts

```ts
import { provideHttpClient } from '@angular/common/http';
import {
  ApplicationConfig,
  provideBrowserGlobalErrorListeners,
  provideZonelessChangeDetection,
} from '@angular/core';

export const appConfig: ApplicationConfig = {
  providers: [
    provideBrowserGlobalErrorListeners(),
    provideZonelessChangeDetection(),
    provideHttpClient(),
  ],
};
```

## src/app/quote.ts

```ts
// Matches one item of the JSON array returned by GET /api/quotes?page=&size=
export interface Quote {
  id: number;
  author: string;
  text: string;
  createdAt: string;
}
```

## src/app/quotes.service.ts

```ts
import { HttpClient, HttpParams } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { Observable } from 'rxjs';
import { Quote } from './quote';

@Injectable({ providedIn: 'root' })
export class QuotesService {
  private readonly http = inject(HttpClient);

  // The API requires both page and size and returns a plain array (no wrapper).
  getQuotes(page: number, size: number): Observable<Quote[]> {
    const params = new HttpParams().set('page', page).set('size', size);
    return this.http.get<Quote[]>('/api/quotes', { params });
  }
}
```

## src/app/app.ts

```ts
import { Component, OnInit, computed, effect, inject, signal } from '@angular/core';
import { Quote } from './quote';
import { QuotesService } from './quotes.service';

type LoadStatus = 'loading' | 'success' | 'error';

@Component({
  selector: 'app-root',
  imports: [],
  templateUrl: './app.html',
  styleUrl: './app.css',
})
export class App implements OnInit {
  private readonly quotesService = inject(QuotesService);

  // Primary signals
  protected readonly quotes = signal<Quote[]>([]);
  protected readonly searchTerm = signal('');

  protected readonly status = signal<LoadStatus>('loading');

  // Derived from both quotes and searchTerm: case-insensitive match on text only.
  protected readonly filteredQuotes = computed(() => {
    const term = this.searchTerm().trim().toLowerCase();
    const all = this.quotes();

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
      error: () => {
        this.status.set('error');
      },
    });
  }

  protected onSearch(event: Event): void {
    this.searchTerm.set((event.target as HTMLInputElement).value);
  }
}
```

## src/app/app.html

```html
<h1>Quotes</h1>

<input
  type="search"
  placeholder="Search quote text"
  [value]="searchTerm()"
  (input)="onSearch($event)"
/>

@switch (status()) {
  @case ('loading') {
    <p>Loading quotes...</p>
  }
  @case ('error') {
    <p>Could not load quotes. Please make sure the Quotes API is running.</p>
  }
  @case ('success') {
    <p>Matching quotes: {{ filteredQuotes().length }}</p>

    @if (quotes().length === 0) {
      <p>No quotes available.</p>
    } @else if (filteredQuotes().length === 0) {
      <p>No quotes match "{{ searchTerm() }}".</p>
    }

    <ul>
      @for (quote of filteredQuotes(); track quote.id) {
        <li>
          <p>{{ quote.text }}</p>
          <p>— {{ quote.author }}</p>
        </li>
      }
    </ul>
  }
}
```

## proxy.conf.json

```json
{
  "/api": {
    "target": "http://localhost:5205",
    "secure": false
  }
}
```

## angular.json (my only edit, lines 80–85)

```text
        "serve": {
          "builder": "@angular/build:dev-server",
          "options": {
            "proxyConfig": "proxy.conf.json"
          },
```
