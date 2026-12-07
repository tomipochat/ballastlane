import { ChangeDetectionStrategy, Component, computed, inject, signal } from '@angular/core';
import { toSignal } from '@angular/core/rxjs-interop';
import { NonNullableFormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { MatButtonModule } from '@angular/material/button';
import { MAT_DIALOG_DATA, MatDialogModule, MatDialogRef } from '@angular/material/dialog';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatIconModule } from '@angular/material/icon';
import { MatInputModule } from '@angular/material/input';
import { MatProgressBarModule } from '@angular/material/progress-bar';
import { MatSelectModule } from '@angular/material/select';
import { MatSlideToggleModule } from '@angular/material/slide-toggle';
import { MatSliderModule } from '@angular/material/slider';
import { Observable } from 'rxjs';
import { toApiError } from '../../core/http/api-error';
import { applyServerErrors } from '../../core/http/apply-server-errors';
import { ENVIRONMENTS, FLAG_RULES, FeatureFlag, FlagEnvironment } from './flag.models';
import { FlagsStore } from './flags.store';

export interface FlagFormDialogData {
  /** Present when editing; absent when creating. */
  flag?: FeatureFlag;
  defaultEnvironment?: FlagEnvironment;
}

/** Create/edit form. Saves through the page's FlagsStore and closes with the saved flag. */
@Component({
  selector: 'app-flag-form-dialog',
  imports: [
    ReactiveFormsModule,
    MatButtonModule,
    MatDialogModule,
    MatFormFieldModule,
    MatIconModule,
    MatInputModule,
    MatProgressBarModule,
    MatSelectModule,
    MatSlideToggleModule,
    MatSliderModule,
  ],
  templateUrl: './flag-form-dialog.html',
  styleUrl: './flag-form-dialog.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class FlagFormDialog {
  private readonly store = inject(FlagsStore);
  private readonly dialogRef = inject<MatDialogRef<FlagFormDialog, FeatureFlag>>(MatDialogRef);
  private readonly data = inject<FlagFormDialogData>(MAT_DIALOG_DATA);

  protected readonly environments = ENVIRONMENTS;
  protected readonly rules = FLAG_RULES;
  protected readonly existing = this.data.flag;
  protected readonly isEdit = this.existing !== undefined;
  protected readonly saving = signal(false);
  protected readonly error = signal<string | null>(null);

  protected readonly form = inject(NonNullableFormBuilder).group({
    key: [
      { value: this.existing?.key ?? '', disabled: this.isEdit },
      [
        Validators.required,
        Validators.minLength(FLAG_RULES.keyMinLength),
        Validators.maxLength(FLAG_RULES.keyMaxLength),
        Validators.pattern(FLAG_RULES.keyPattern),
      ],
    ],
    name: [this.existing?.name ?? '', [Validators.required, Validators.maxLength(FLAG_RULES.nameMaxLength)]],
    description: [this.existing?.description ?? '', Validators.maxLength(FLAG_RULES.descriptionMaxLength)],
    environment: [
      {
        value: this.existing?.environment ?? this.data.defaultEnvironment ?? ('Development' as FlagEnvironment),
        disabled: this.isEdit,
      },
    ],
    isEnabled: [this.existing?.isEnabled ?? false],
    rolloutPercentage: [this.existing?.rolloutPercentage ?? 100, [Validators.min(0), Validators.max(100)]],
  });

  private readonly values = toSignal(this.form.valueChanges, { initialValue: this.form.getRawValue() });

  /** Surfaces the promotion rule before the user hits it. */
  protected readonly showPromotionHint = computed(() => {
    const environment = this.isEdit ? this.existing!.environment : this.values().environment;
    return environment === 'Production' && this.values().isEnabled === true && !this.existing?.isEnabled;
  });

  protected formatPercent(value: number): string {
    return `${value}%`;
  }

  protected save(): void {
    if (this.form.invalid || this.saving()) {
      this.form.markAllAsTouched();
      return;
    }

    this.saving.set(true);
    this.error.set(null);

    const value = this.form.getRawValue();
    const common = {
      name: value.name.trim(),
      description: value.description.trim() || null,
      isEnabled: value.isEnabled,
      rolloutPercentage: value.rolloutPercentage,
    };

    const request$: Observable<FeatureFlag> = this.existing
      ? this.store.update(this.existing.id, common)
      : this.store.create({ ...common, key: value.key, environment: value.environment });

    request$.subscribe({
      next: (flag) => this.dialogRef.close(flag),
      error: (err: unknown) => {
        const apiError = toApiError(err);
        // Field errors go next to their field; rule violations (409/422) go in the banner.
        if (!applyServerErrors(this.form, apiError) || apiError.status !== 400) {
          this.error.set(apiError.message);
        }
        this.saving.set(false);
      },
    });
  }
}
