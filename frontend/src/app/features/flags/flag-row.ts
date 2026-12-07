import { DatePipe } from '@angular/common';
import { ChangeDetectionStrategy, Component, input, output } from '@angular/core';
import { MatButtonModule } from '@angular/material/button';
import { MatIconModule } from '@angular/material/icon';
import { MatMenuModule } from '@angular/material/menu';
import { MatSlideToggle, MatSlideToggleChange } from '@angular/material/slide-toggle';
import { MatTooltipModule } from '@angular/material/tooltip';
import { FeatureFlag } from './flag.models';

/** Presentational: renders one flag and emits user intents. Knows nothing about HTTP or state. */
@Component({
  selector: 'app-flag-row',
  imports: [DatePipe, MatButtonModule, MatIconModule, MatMenuModule, MatSlideToggle, MatTooltipModule],
  templateUrl: './flag-row.html',
  styleUrl: './flag-row.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class FlagRow {
  readonly flag = input.required<FeatureFlag>();
  readonly pending = input(false);
  /** 1-based position in the list, shown as "01", "02"... */
  readonly index = input(1);

  readonly toggled = output<FeatureFlag>();
  readonly edit = output<FeatureFlag>();
  readonly remove = output<FeatureFlag>();
  readonly evaluate = output<FeatureFlag>();

  protected onToggle(event: MatSlideToggleChange): void {
    // The switch only moves once the API confirms (the parent updates `flag`); a rejected
    // change, like enabling Production before Staging, must not leave it looking "on".
    event.source.checked = this.flag().isEnabled;
    this.toggled.emit(this.flag());
  }
}
