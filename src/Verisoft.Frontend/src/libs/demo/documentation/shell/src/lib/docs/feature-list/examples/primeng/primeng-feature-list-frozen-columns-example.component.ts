import { Component } from '@angular/core';
import {
  DOCS_CODE_LANG,
  DocumentationCodeBuilder,
} from '@verisoft/demo-documentation-ui';
import { FeatureListColumnDirective } from '@verisoft/ui-core';
import { FeatureListComponent } from '@verisoft/ui-primeng';
import { carData } from '../../../data';

const template = `
<div class="row" style="height: 420px; max-width: 600px">
  <v-feature-list title="Demo car list" tableName="DemoFrozen" [datasource]="data">
    <v-feature-list-column id="type" headerName="Type" width="150px" [frozen]="true" />
    <v-feature-list-column id="model" headerName="Model" width="150px" [frozen]="true" />
    <v-feature-list-column id="year" headerName="Year" width="300px" />
    <v-feature-list-column id="quantity" headerName="QTY" width="300px" />
    <v-feature-list-column id="price" headerName="Price" width="300px" />
  </v-feature-list>
</div>
`;

@Component({
    selector: 'v-doc-primeng-feature-list-frozen-columns-example',
    imports: [FeatureListComponent, FeatureListColumnDirective],
    template: template
})
export class PrimengFeatureListFrozenColumnsExampleComponent {
  code = new DocumentationCodeBuilder()
    .addCode(template, DOCS_CODE_LANG.HTML)
    .buildCode();

  data = carData;
}
