import {
  afterNextRender,
  booleanAttribute,
  Component,
  DestroyRef,
  ElementRef,
  inject,
  input,
  viewChild,
} from '@angular/core';

// All values are in the units of the drawing, whose viewBox is "-10 -10 220 220".
const CANVAS_START = -10;
const CANVAS_SIZE = 220;
const EYES_CENTER = { x: 101, y: 95 };
const PUPILS_AT_REST = { x: 5, y: -2 };
// The eye has a radius of 22 and the pupil 11.4, so 8 keeps the pupil inside the eye.
const PUPILS_REACH = 8;

@Component({
  selector: 'app-mo',
  templateUrl: './mo.html',
  styleUrl: './mo.css',
})
export class Mo {
  readonly followPointer = input(false, { transform: booleanAttribute });

  private readonly drawing = viewChild.required<ElementRef<SVGSVGElement>>('drawing');
  private readonly pupils = viewChild.required<ElementRef<SVGGElement>>('pupils');

  constructor() {
    const listeners = new AbortController();
    inject(DestroyRef).onDestroy(() => listeners.abort());

    afterNextRender(() => {
      if (!this.followPointer()) {
        return;
      }

      let latest: PointerEvent | undefined;
      const follow = (event: PointerEvent): void => {
        // At most one move per frame, to the latest position, even with a very fast mouse.
        const alreadyWaiting = latest !== undefined;
        latest = event;
        if (alreadyWaiting) {
          return;
        }
        requestAnimationFrame(() => {
          if (latest) {
            this.lookAt(latest.clientX, latest.clientY);
          }
          latest = undefined;
        });
      };

      const options = { passive: true, signal: listeners.signal };
      window.addEventListener('pointermove', follow, options);
      window.addEventListener('pointerdown', follow, options);
    });
  }

  private lookAt(screenX: number, screenY: number): void {
    const box = this.drawing().nativeElement.getBoundingClientRect();
    const unitsPerPixel = CANVAS_SIZE / box.width;
    const x = (screenX - box.left) * unitsPerPixel + CANVAS_START - EYES_CENTER.x;
    const y = (screenY - box.top) * unitsPerPixel + CANVAS_START - EYES_CENTER.y;

    // Close to Mo the pupils move a little; farther away they stop at the edge of the eye.
    const pull = PUPILS_REACH / Math.max(Math.hypot(x, y), CANVAS_SIZE / 2);
    const moveX = x * pull - PUPILS_AT_REST.x;
    const moveY = y * pull - PUPILS_AT_REST.y;
    this.pupils().nativeElement.style.transform = `translate(${moveX}px, ${moveY}px)`;
  }
}
