import { afterEveryRender, DestroyRef, Directive, ElementRef, inject } from '@angular/core';

export const FROZEN_COLUMN_CLASS = 'v-frozen-column';

@Directive({
  // eslint-disable-next-line @angular-eslint/directive-selector
  selector: '[vFrozenColumns]',
  standalone: true,
})
export class FrozenColumnsDirective {
  private readonly host = inject<ElementRef<HTMLElement>>(ElementRef).nativeElement;

  private readonly resizeObserver =
    typeof ResizeObserver === 'undefined'
      ? undefined
      : new ResizeObserver(() => this.updatePositions());

  constructor() {
    afterEveryRender(() => this.refresh());
    inject(DestroyRef).onDestroy(() => this.resizeObserver?.disconnect());
  }

  updatePositions(): void {
    const table = this.host.querySelector('table');
    const headerRow = table?.tHead?.rows[0];
    if (!table || !headerRow) {
      return;
    }

    const offsets = new Map<number, number>();
    let left = 0;
    Array.from(headerRow.cells).forEach((cell, index) => {
      if (cell.classList.contains(FROZEN_COLUMN_CLASS)) {
        offsets.set(index, left);
        left += cell.offsetWidth;
      }
    });

    Array.from(table.rows).forEach((row) =>
      offsets.forEach((offset, index) => {
        const cell = row.cells[index];
        if (cell?.classList.contains(FROZEN_COLUMN_CLASS)) {
          const value = `${offset}px`;
          if (cell.style.left !== value) {
            cell.style.left = value;
          }
        }
      })
    );
  }

  private refresh(): void {
    this.host
      .querySelectorAll(`th.${FROZEN_COLUMN_CLASS}`)
      .forEach((cell) => this.resizeObserver?.observe(cell, { box: 'border-box' }));
    this.updatePositions();
  }
}
