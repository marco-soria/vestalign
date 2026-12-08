import { ComponentFixture, TestBed } from '@angular/core/testing';
import { MatDialogRef } from '@angular/material/dialog';
import { DeleteDataDialog } from './delete-data-dialog';

describe('DeleteDataDialog', () => {
  let closedWith: unknown[];
  let fixture: ComponentFixture<DeleteDataDialog>;
  let element: HTMLElement;

  beforeEach(() => {
    closedWith = [];
    TestBed.configureTestingModule({
      providers: [
        { provide: MatDialogRef, useValue: { close: (v: unknown) => closedWith.push(v) } },
      ],
    });
    fixture = TestBed.createComponent(DeleteDataDialog);
    fixture.detectChanges();
    element = fixture.nativeElement as HTMLElement;
  });

  const text = (e: Element | null) => e?.textContent?.replace(/\s+/g, ' ').trim();
  const confirm = () =>
    Array.from(element.querySelectorAll('button')).find((b) => text(b) === 'Delete permanently')!;
  const type = (value: string) => {
    const input = element.querySelector('input')!;
    input.value = value;
    input.dispatchEvent(new Event('input'));
    fixture.detectChanges();
  };

  it('shows the warning, Cancel and a disabled Delete permanently', () => {
    expect(text(element.querySelector('#delete-data-warning'))).toBe(
      'This permanently deletes your answers, risk profiles and recommendations. It cannot be undone. Your sign-in account is not deleted; if you sign in again, you start with no data. Type DELETE to confirm.',
    );
    expect(Array.from(element.querySelectorAll('button')).map(text)).toEqual([
      'Cancel',
      'Delete permanently',
    ]);
    expect(confirm().getAttribute('aria-disabled')).toBe('true');
  });

  it.each(['', 'delete', 'DELET', 'DELETE NOW'])('does not close for "%s"', (value) => {
    type(value);

    confirm().click();

    expect(confirm().getAttribute('aria-disabled')).toBe('true');
    expect(closedWith).toEqual([]);
  });

  it('closes with true once DELETE is typed', () => {
    type(' DELETE ');

    confirm().click();

    expect(confirm().getAttribute('aria-disabled')).not.toBe('true');
    expect(closedWith).toEqual([true]);
  });
});
