import { Component } from '@angular/core';
import {
  DOCS_CODE_LANG,
  DocumentationCodeBuilder,
} from '@verisoft/demo-documentation-ui';
import { ColumnDefinition } from '@verisoft/ui-core';
import { TableComponent } from '@verisoft/ui-primeng';
import { Car, carData } from '../../../data';

const template = `
<div style="height: 300px; max-width: 600px">
  <v-table [columns]="columns" [data]="data">
  </v-table>
</div>
`;

const typescript = `columns: ColumnDefinition<Car>[] = [
    { id: 'type', headerName: 'Type', width: 150, frozen: true },
    { id: 'model', headerName: 'Model', width: 150, frozen: true },
    { id: 'year', headerName: 'Year', width: 300 },
    { id: 'quantity', headerName: 'QTY', width: 300 },
    { id: 'price', headerName: 'Price', width: 300 },
  ];`;

@Component({
    selector: 'v-doc-primeng-table-frozen-columns-example',
    imports: [TableComponent],
    template: template
})
export class PrimengTableFrozenColumnsExampleComponent {
  code = new DocumentationCodeBuilder()
    .addCode(template, DOCS_CODE_LANG.HTML)
    .addCode(typescript, DOCS_CODE_LANG.TS)
    .buildCode();

  columns: ColumnDefinition<Car>[] = [
    { id: 'type', headerName: 'Type', width: 150, frozen: true },
    { id: 'model', headerName: 'Model', width: 150, frozen: true },
    { id: 'year', headerName: 'Year', width: 300 },
    { id: 'quantity', headerName: 'QTY', width: 300 },
    { id: 'price', headerName: 'Price', width: 300 },
  ];
  data = carData;
}
