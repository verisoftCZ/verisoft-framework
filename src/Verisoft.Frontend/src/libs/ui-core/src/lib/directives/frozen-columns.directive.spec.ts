import { Component } from '@angular/core';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { By } from '@angular/platform-browser';
import { FrozenColumnsDirective } from './frozen-columns.directive';

@Component({
  imports: [FrozenColumnsDirective],
  template: `
    <div vFrozenColumns>
      <table>
        <thead>
          <tr>
            <th class="v-frozen-column">a</th>
            <th>b</th>
            <th class="v-frozen-column">c</th>
            <th class="v-frozen-column">d</th>
          </tr>
        </thead>
        <tbody>
          <tr>
            <td class="v-frozen-column">1</td>
            <td>2</td>
            <td class="v-frozen-column">3</td>
            <td class="v-frozen-column">4</td>
          </tr>
          <tr>
            <td colspan="4">detail</td>
          </tr>
        </tbody>
      </table>
    </div>
  `,
})
class HostComponent {}

describe('FrozenColumnsDirective', () => {
  let fixture: ComponentFixture<HostComponent>;

  const lefts = (selector: string): string[] =>
    Array.from<HTMLTableCellElement>(fixture.nativeElement.querySelectorAll(selector)).map((x) => x.style.left);

  beforeEach(() => {
    fixture = TestBed.createComponent(HostComponent);
    fixture.detectChanges();

    const headers: HTMLElement[] = Array.from(fixture.nativeElement.querySelectorAll('th'));
    [100, 500, 80, 60].forEach((width, index) =>
      Object.defineProperty(headers[index], 'offsetWidth', { value: width })
    );

    fixture.debugElement
      .query(By.directive(FrozenColumnsDirective))
      .injector.get(FrozenColumnsDirective)
      .updatePositions();
  });

  it('offsets frozen cells only by the width of preceding frozen columns', () => {
    expect(lefts('th')).toEqual(['0px', '', '100px', '180px']);
    expect(lefts('td')).toEqual(['0px', '', '100px', '180px', '']);
  });
});
