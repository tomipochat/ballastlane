import { ComponentFixture, TestBed } from '@angular/core/testing';
import { FeatureFlag } from './flag.models';
import { FlagRow } from './flag-row';
import { aFlag } from './testing';

describe('FlagRow', () => {
  let fixture: ComponentFixture<FlagRow>;
  let element: HTMLElement;

  async function render(flag: FeatureFlag, pending = false): Promise<void> {
    fixture.componentRef.setInput('flag', flag);
    fixture.componentRef.setInput('pending', pending);
    await fixture.whenStable();
  }

  beforeEach(() => {
    fixture = TestBed.createComponent(FlagRow);
    element = fixture.nativeElement;
  });

  it('shows name, key, environment and rollout', async () => {
    await render(aFlag({ environment: 'Staging', rolloutPercentage: 40 }));

    expect(element.querySelector('.name')?.textContent).toContain('New checkout');
    expect(element.querySelector('.key')?.textContent).toContain('new-checkout');
    expect(element.querySelector('.env')?.textContent).toContain('Staging');
    expect(element.querySelector('.env')?.classList).toContain('env-staging');
    expect(element.querySelector('.rollout strong')?.textContent).toContain('40%');
  });

  it('shows an effective rollout of 0% when the flag is disabled', async () => {
    await render(aFlag({ isEnabled: false, rolloutPercentage: 80 }));

    expect(element.querySelector('.rollout strong')?.textContent).toContain('0%');
    expect(element.querySelector('.row')?.classList).toContain('off');
  });

  it('emits toggled but keeps the switch where it was until the parent updates the flag', async () => {
    const flag = aFlag({ isEnabled: false });
    await render(flag);
    const emitted: FeatureFlag[] = [];
    fixture.componentInstance.toggled.subscribe((f) => emitted.push(f));

    element.querySelector<HTMLButtonElement>('button[role="switch"]')!.click();
    await fixture.whenStable();

    expect(emitted).toEqual([flag]);
    expect(element.querySelector('button[role="switch"]')?.getAttribute('aria-checked')).toBe('false');
  });

  it('disables actions while a request is pending', async () => {
    await render(aFlag(), true);

    expect(element.querySelector<HTMLButtonElement>('button[role="switch"]')!.disabled).toBe(true);
  });
});
