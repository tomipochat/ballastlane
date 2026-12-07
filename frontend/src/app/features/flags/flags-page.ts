import { ChangeDetectionStrategy, Component, DestroyRef, Injector, inject } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { NonNullableFormBuilder, ReactiveFormsModule } from '@angular/forms';
import { MatButtonModule } from '@angular/material/button';
import { MatButtonToggleModule } from '@angular/material/button-toggle';
import { MatDialog } from '@angular/material/dialog';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatIconModule } from '@angular/material/icon';
import { MatInputModule } from '@angular/material/input';
import { MatProgressBarModule } from '@angular/material/progress-bar';
import { MatSnackBar } from '@angular/material/snack-bar';
import { debounceTime, distinctUntilChanged, filter, switchMap } from 'rxjs';
import { toApiError } from '../../core/http/api-error';
import { ConfirmDialog, ConfirmDialogData } from '../../shared/confirm-dialog';
import { EvaluateDialog } from './evaluate-dialog';
import { FlagFormDialog, FlagFormDialogData } from './flag-form-dialog';
import { FlagRow } from './flag-row';
import { ENVIRONMENTS, FeatureFlag, FlagEnvironment } from './flag.models';
import { FlagsStore } from './flags.store';

/** Container: wires the store to the UI and owns dialogs and notifications. */
@Component({
  selector: 'app-flags-page',
  imports: [
    ReactiveFormsModule,
    MatButtonModule,
    MatButtonToggleModule,
    MatFormFieldModule,
    MatIconModule,
    MatInputModule,
    MatProgressBarModule,
    FlagRow,
  ],
  providers: [FlagsStore],
  templateUrl: './flags-page.html',
  styleUrl: './flags-page.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class FlagsPage {
  protected readonly store = inject(FlagsStore);
  private readonly dialog = inject(MatDialog);
  private readonly snackBar = inject(MatSnackBar);
  private readonly injector = inject(Injector);
  private readonly destroyRef = inject(DestroyRef);

  protected readonly environments = ENVIRONMENTS;
  protected readonly search = inject(NonNullableFormBuilder).control('');

  constructor() {
    this.store.load();
    this.search.valueChanges
      .pipe(debounceTime(300), distinctUntilChanged(), takeUntilDestroyed())
      .subscribe((term) => this.store.setSearch(term));
  }

  protected onEnvironmentChange(value: FlagEnvironment | 'All'): void {
    this.store.setEnvironment(value === 'All' ? null : value);
  }

  protected clearSearch(): void {
    this.search.setValue('');
  }

  protected openCreate(): void {
    this.openForm({ defaultEnvironment: this.store.filter().environment ?? undefined }, 'created');
  }

  protected openEdit(flag: FeatureFlag): void {
    this.openForm({ flag }, 'updated');
  }

  protected toggle(flag: FeatureFlag): void {
    this.store.toggle(flag).subscribe({
      next: (updated) =>
        this.notify(`${updated.key} ${updated.isEnabled ? 'enabled' : 'disabled'} in ${updated.environment}`),
      error: (err: unknown) => this.notify(toApiError(err).message, true),
    });
  }

  protected confirmDelete(flag: FeatureFlag): void {
    const data: ConfirmDialogData = {
      title: 'Delete flag?',
      message: `"${flag.key}" will be removed from ${flag.environment}. Client apps asking for it will get "not found".`,
      confirmLabel: 'Delete',
      destructive: true,
    };

    this.dialog
      .open<ConfirmDialog, ConfirmDialogData, boolean>(ConfirmDialog, { data, width: '420px' })
      .afterClosed()
      .pipe(
        filter((confirmed) => confirmed === true),
        switchMap(() => this.store.remove(flag)),
        takeUntilDestroyed(this.destroyRef),
      )
      .subscribe({
        next: () => this.notify(`${flag.key} deleted from ${flag.environment}`),
        error: (err: unknown) => this.notify(toApiError(err).message, true),
      });
  }

  protected openEvaluate(flag: FeatureFlag): void {
    this.dialog.open(EvaluateDialog, { data: flag, width: '480px', autoFocus: 'first-tabbable' });
  }

  private openForm(data: FlagFormDialogData, verb: string): void {
    this.dialog
      .open<FlagFormDialog, FlagFormDialogData, FeatureFlag>(FlagFormDialog, {
        data,
        width: '560px',
        maxWidth: '95vw',
        // The dialog saves through this page's FlagsStore, so it must share our injector.
        injector: this.injector,
      })
      .afterClosed()
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe((flag) => {
        if (flag) {
          this.notify(`${flag.key} ${verb} in ${flag.environment}`);
        }
      });
  }

  private notify(message: string, isError = false): void {
    this.snackBar.open(message, 'Dismiss', {
      duration: isError ? 6000 : 3000,
      panelClass: isError ? 'snack-error' : undefined,
    });
  }
}
