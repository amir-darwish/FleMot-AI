import { Component, inject } from '@angular/core';
import { RouterLink } from '@angular/router';
import { Mo } from '../shared/mo/mo';
import { Texts } from '../shared/texts/texts';

@Component({
  selector: 'app-visitor-home',
  imports: [Mo, RouterLink],
  templateUrl: './visitor-home.html',
  styleUrl: './visitor-home.css',
})
export class VisitorHome {
  protected readonly texts = inject(Texts);
}
