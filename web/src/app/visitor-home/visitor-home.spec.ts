import { TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { VisitorHome } from './visitor-home';

describe('VisitorHome', () => {
  async function render(): Promise<HTMLElement> {
    TestBed.configureTestingModule({ providers: [provideRouter([])] });
    const fixture = TestBed.createComponent(VisitorHome);
    await fixture.whenStable();
    return fixture.nativeElement as HTMLElement;
  }

  it('shows the title with the highlighted word', async () => {
    const page = await render();
    const title = page.querySelector('h1');
    expect(title?.textContent?.replace(/\s+/g, ' ').trim()).toBe('Every word has its sentence.');
    expect(title?.querySelector('mark')?.textContent).toBe('word');
  });

  it('links to sign up and sign in', async () => {
    const page = await render();
    const links = Array.from(page.querySelectorAll('a'), (link) => [
      link.textContent?.trim(),
      link.getAttribute('href'),
    ]);
    expect(links).toEqual([
      ['Create a free account', '/sign-up'],
      ['I already have an account', '/sign-in'],
    ]);
  });
});
