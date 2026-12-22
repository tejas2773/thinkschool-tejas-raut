import { HttpErrorResponse } from '@angular/common/http';
import {
  Component,
  ElementRef,
  Injector,
  afterNextRender,
  inject,
  signal,
  viewChild,
} from '@angular/core';
import {
  AbstractControl,
  FormControl,
  FormGroup,
  ReactiveFormsModule,
  ValidationErrors,
  Validators,
} from '@angular/forms';
import { QuotesService } from './quotes.service';

type FieldName = 'author' | 'text';

// Same limits and messages as Quote.Create in the API.
const MAX_AUTHOR_LENGTH = 200;
const MAX_TEXT_LENGTH = 1000;

const FIELD_NAMES: readonly FieldName[] = ['author', 'text']; // in visual order

const FIELD_MESSAGES: Record<FieldName, { required: string; maxlength: string }> = {
  author: {
    required: 'Author is required.',
    maxlength: `Author must be 1–${MAX_AUTHOR_LENGTH} characters.`,
  },
  text: {
    required: 'Quote text is required.',
    maxlength: `Quote text must be 1–${MAX_TEXT_LENGTH} characters.`,
  },
};

// Validators.required accepts "   ", but the API rejects whitespace-only values.
function notBlank(control: AbstractControl<string>): ValidationErrors | null {
  // White_Space matches .NET's IsNullOrWhiteSpace; trim() differs for U+0085 and U+FEFF.
  return /^\p{White_Space}*$/u.test(control.value) ? { required: true } : null;
}

@Component({
  selector: 'app-create-quote-form',
  imports: [ReactiveFormsModule],
  templateUrl: './create-quote-form.html',
})
export class CreateQuoteForm {
  private readonly quotesService = inject(QuotesService);
  private readonly injector = inject(Injector);

  private readonly authorInput = viewChild.required<ElementRef<HTMLInputElement>>('authorInput');
  private readonly textInput = viewChild.required<ElementRef<HTMLTextAreaElement>>('textInput');

  protected readonly form = new FormGroup({
    author: new FormControl('', {
      nonNullable: true,
      validators: [notBlank, Validators.maxLength(MAX_AUTHOR_LENGTH)],
    }),
    text: new FormControl('', {
      nonNullable: true,
      validators: [notBlank, Validators.maxLength(MAX_TEXT_LENGTH)],
    }),
  });

  // Changing these signals also refreshes the view after a response (the app is zoneless).
  protected readonly submitting = signal(false);
  protected readonly statusMessage = signal('');
  protected readonly formError = signal('');

  // The message to show for a field, or null while it is valid or untouched.
  protected fieldError(name: FieldName): string | null {
    const control = this.form.controls[name];

    if (!control.touched || !control.errors) {
      return null;
    }

    const serverMessage: unknown = control.errors['server'];

    if (typeof serverMessage === 'string') {
      return serverMessage;
    }

    return control.hasError('required')
      ? FIELD_MESSAGES[name].required
      : FIELD_MESSAGES[name].maxlength;
  }

  protected submit(): void {
    if (this.submitting()) {
      return;
    }

    this.statusMessage.set('');
    this.formError.set('');

    if (this.form.invalid) {
      this.form.markAllAsTouched();
      this.focusFirstInvalidField();
      return;
    }

    this.submitting.set(true);
    this.statusMessage.set('Saving quote…');

    // Values are sent untrimmed: the API stores and measures them as typed.
    this.quotesService.createQuote(this.form.getRawValue()).subscribe({
      next: () => {
        this.submitting.set(false);
        this.form.reset();
        this.statusMessage.set('Quote created successfully.');
      },
      error: (err: HttpErrorResponse) => {
        this.submitting.set(false);
        this.statusMessage.set('');
        this.showServerError(err);
      },
    });
  }

  private showServerError(err: HttpErrorResponse): void {
    if (err.status === 400 && this.applyFieldErrors(err.error)) {
      this.focusFirstInvalidField();
      return;
    }

    switch (err.status) {
      case 400:
        this.formError.set('The quote was rejected as invalid. Please check it and try again.');
        break;
      case 401:
        this.formError.set('Quote not saved: your access token is missing or has expired.');
        break;
      case 403:
        this.formError.set('Quote not saved: you do not have permission to create quotes.');
        break;
      default:
        this.formError.set('Could not save the quote. Please try again.');
    }
  }

  // Copies `errors.author` / `errors.text` from the API's problem details onto the controls.
  // Angular clears each one when that field's value next changes.
  private applyFieldErrors(body: unknown): boolean {
    const errors = (body as { errors?: Partial<Record<FieldName, string[]>> } | null)?.errors;
    let applied = false;

    for (const name of FIELD_NAMES) {
      const message = errors?.[name]?.[0];

      if (message) {
        const control = this.form.controls[name];
        control.setErrors({ server: message });
        control.markAsTouched();
        applied = true;
      }
    }

    return applied;
  }

  // Waits for the render so the error linked by aria-describedby exists when focus arrives.
  private focusFirstInvalidField(): void {
    const field = this.form.controls.author.invalid ? this.authorInput() : this.textInput();

    afterNextRender(() => field.nativeElement.focus(), { injector: this.injector });
  }
}
