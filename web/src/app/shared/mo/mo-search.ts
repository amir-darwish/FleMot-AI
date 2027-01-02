import { Component } from '@angular/core';

/** Mo with a magnifying glass, while a search runs. The drawing is docs/design/mo/mo-search.svg. */
@Component({
  selector: 'app-mo-search',
  templateUrl: './mo-search.svg',
  styleUrl: './mo-search.css',
  host: { 'aria-hidden': 'true' },
})
export class MoSearch {}
