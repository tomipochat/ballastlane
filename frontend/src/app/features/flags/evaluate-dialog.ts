import { ChangeDetectionStrategy, Component, inject, signal } from '@angular/core';
import { NonNullableFormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { MatButtonModule } from '@angular/material/button';
import { MAT_DIALOG_DATA, MatDialogModule } from '@angular/material/dialog';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatIconModule } from '@angular/material/icon';
import { MatInputModule } from '@angular/material/input';
import { toApiError } from '../../core/http/api-error';
import { FeatureFlag, FlagEvaluation } from './flag.models';
import { FlagsApi } from './flags.api';

/**
 * Calls the public evaluation endpoint, the same one a client app would use, to show
 * what a given user would get from this flag.
 */
@Component({
  selector: 'app-evaluate-dialog',
  imports: [ReactiveFormsModule, MatButtonModule, MatDialogModule, MatFormFieldModule, MatIconModule, MatInputModule],
  templateUrl: './evaluate-dialog.html',
  styleUrl: './evaluate-dialog.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class EvaluateDialog {
  private readonly api = inject(FlagsApi);
  protected readonly flag = inject<FeatureFlag>(MAT_DIALOG_DATA);

  protected readonly result = signal<FlagEvaluation | null>(null);
  protected readonly error = signal<string | null>(null);
  protected readonly loading = signal(false);

  protected readonly subject = inject(NonNullableFormBuilder).control('user-42', Validators.required);

  protected evaluate(event: Event): void {
    // A plain <form> (no FormGroup directive) would otherwise do a native, page-reloading submit.
    event.preventDefault();
    if (this.subject.invalid || this.loading()) {
      return;
    }

    this.loading.set(true);
    this.error.set(null);
    this.api.evaluate(this.flag.key, this.flag.environment, this.subject.value.trim()).subscribe({
      next: (result) => {
        this.result.set(result);
        this.loading.set(false);
      },
      error: (err: unknown) => {
        this.error.set(toApiError(err).message);
        this.loading.set(false);
      },
    });
  }
}
