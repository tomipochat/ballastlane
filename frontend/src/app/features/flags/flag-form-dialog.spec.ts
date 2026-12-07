import { HttpErrorResponse } from '@angular/common/http';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { MAT_DIALOG_DATA, MatDialogRef } from '@angular/material/dialog';
import { of, throwError } from 'rxjs';
import { FlagFormDialog, FlagFormDialogData } from './flag-form-dialog';
import { FlagsStore } from './flags.store';
import { aFlag } from './testing';

describe('FlagFormDialog', () => {
  let fixture: ComponentFixture<FlagFormDialog>;
  let element: HTMLElement;
  const store = { create: vi.fn(), update: vi.fn() };
  const dialogRef = { close: vi.fn() };

  async function open(data: FlagFormDialogData): Promise<void> {
    TestBed.configureTestingModule({
      providers: [
        { provide: FlagsStore, useValue: store },
        { provide: MatDialogRef, useValue: dialogRef },
        { provide: MAT_DIALOG_DATA, useValue: data },
      ],
    });
    fixture = TestBed.createComponent(FlagFormDialog);
    element = fixture.nativeElement;
    await fixture.whenStable();
  }

  function input(selector: string): HTMLInputElement {
    return element.querySelector<HTMLInputElement>(selector)!;
  }

  async function type(selector: string, value: string): Promise<void> {
    const el = input(selector);
    el.value = value;
    el.dispatchEvent(new Event('input'));
    await fixture.whenStable();
  }

  async function submit(): Promise<void> {
    element.querySelector('form')!.dispatchEvent(new Event('submit'));
    await fixture.whenStable();
  }

  beforeEach(() => {
    vi.clearAllMocks();
  });

  it('does not call the API while the form is invalid', async () => {
    await open({});
    await type('input[formControlName="key"]', 'Not Valid');

    await submit();

    expect(store.create).not.toHaveBeenCalled();
    expect(element.textContent).toContain('Lowercase letters and digits separated by single hyphens');
    expect(element.textContent).toContain('Name is required');
  });

  it('creates a flag with trimmed values and closes with the result', async () => {
    const created = aFlag({ key: 'beta-dashboard' });
    store.create.mockReturnValue(of(created));
    await open({ defaultEnvironment: 'Staging' });
    await type('input[formControlName="key"]', 'beta-dashboard');
    await type('input[formControlName="name"]', '  Beta dashboard  ');

    await submit();

    expect(store.create).toHaveBeenCalledWith({
      key: 'beta-dashboard',
      name: 'Beta dashboard',
      description: null,
      environment: 'Staging',
      isEnabled: false,
      rolloutPercentage: 100,
    });
    expect(dialogRef.close).toHaveBeenCalledWith(created);
  });

  it('in edit mode locks key and environment and sends only mutable fields', async () => {
    const flag = aFlag({ id: 'f9', environment: 'Production', rolloutPercentage: 25 });
    store.update.mockReturnValue(of(flag));
    await open({ flag });

    expect(input('input[formControlName="key"]').disabled).toBe(true);
    await type('input[formControlName="name"]', 'Renamed');
    await submit();

    expect(store.update).toHaveBeenCalledWith('f9', {
      name: 'Renamed',
      description: 'Redesigned checkout',
      isEnabled: true,
      rolloutPercentage: 25,
    });
  });

  it('shows business-rule failures from the API in the error banner and stays open', async () => {
    store.create.mockReturnValue(
      throwError(
        () =>
          new HttpErrorResponse({
            status: 422,
            error: { title: 'Business rule violated.', detail: "'x' can only be enabled in Production after Staging." },
          }),
      ),
    );
    await open({});
    await type('input[formControlName="key"]', 'x-flag');
    await type('input[formControlName="name"]', 'X');

    await submit();

    expect(element.querySelector('[role="alert"]')?.textContent).toContain('can only be enabled in Production');
    expect(dialogRef.close).not.toHaveBeenCalled();
  });

  it('puts server validation errors next to the matching field', async () => {
    store.create.mockReturnValue(
      throwError(
        () =>
          new HttpErrorResponse({
            status: 400,
            error: { title: 'Validation', errors: { name: ['Name is reserved.'] } },
          }),
      ),
    );
    await open({});
    await type('input[formControlName="key"]', 'x-flag');
    await type('input[formControlName="name"]', 'X');

    await submit();

    expect(element.querySelector('mat-error')?.textContent).toContain('Name is reserved.');
    expect(element.querySelector('[role="alert"]')).toBeNull();
  });
});
