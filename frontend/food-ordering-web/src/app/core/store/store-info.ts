import { Injectable } from '@angular/core';
import { storeResource } from '../api/catalogue-api';

/** App-wide store information (fees, opening hours, open/closed), loaded once. */
@Injectable({ providedIn: 'root' })
export class StoreInfoService {
  readonly resource = storeResource();
  readonly info = () => (this.resource.hasValue() ? this.resource.value() : undefined);
}
