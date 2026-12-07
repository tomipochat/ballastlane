import { ChangeDetectionStrategy, Component, inject } from '@angular/core';
import { Theme, ThemeService } from '../core/theme/theme.service';

/** Pill-shaped LIGHT / DARK switch. */
@Component({
  selector: 'app-theme-toggle',
  template: `
    <div class="toggle" role="radiogroup" aria-label="Color theme">
      @for (option of options; track option) {
        <button
          type="button"
          role="radio"
          [attr.aria-checked]="theme.theme() === option"
          [class.active]="theme.theme() === option"
          (click)="theme.set(option)"
        >
          {{ option }}
        </button>
      }
    </div>
  `,
  styles: `
    .toggle {
      display: inline-flex;
      gap: 2px;
      padding: 3px;
      border: 1px solid var(--app-border);
      border-radius: 999px;
      background: var(--mat-sys-surface);
    }

    button {
      padding: 5px 11px;
      border: 0;
      border-radius: 999px;
      background: transparent;
      color: var(--app-muted);
      font-family: var(--app-font-mono);
      font-size: 11px;
      font-weight: 500;
      text-transform: uppercase;
      cursor: pointer;

      &.active {
        background: var(--mat-sys-on-surface);
        color: var(--mat-sys-surface);
      }

      &:focus-visible {
        outline: 2px solid var(--app-blue);
        outline-offset: 1px;
      }
    }
  `,
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class ThemeToggle {
  protected readonly theme = inject(ThemeService);
  protected readonly options: Theme[] = ['light', 'dark'];
}
