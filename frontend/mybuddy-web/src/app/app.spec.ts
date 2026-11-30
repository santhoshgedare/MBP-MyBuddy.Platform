import { TestBed } from '@angular/core/testing';
import { App } from './app';

describe('App', () => {
  beforeEach(async () => {
    await TestBed.configureTestingModule({ imports: [App] }).compileComponents();
  });

  it('renders the foundation overview', async () => {
    const fixture = TestBed.createComponent(App);
    await fixture.whenStable();
    const compiled = fixture.nativeElement as HTMLElement;
    expect(compiled.querySelector('h1')?.textContent).toContain('Welcome to MyBuddy');
    expect(compiled.textContent).toContain('PLANNED');
  });

  it('toggles theme and navigation', async () => {
    const fixture = TestBed.createComponent(App);
    await fixture.whenStable();
    const compiled = fixture.nativeElement as HTMLElement;
    const theme = compiled.querySelector<HTMLButtonElement>('[aria-label="Switch to dark theme"]')!;
    const menu = compiled.querySelector<HTMLButtonElement>('[aria-controls="navigation"]')!;
    const initiallyExpanded = menu.getAttribute('aria-expanded') === 'true';
    theme.click();
    menu.click();
    await fixture.whenStable();
    expect(compiled.querySelector('.workspace')?.classList.contains('dark')).toBe(true);
    expect(menu.getAttribute('aria-expanded')).toBe(String(!initiallyExpanded));
    compiled.querySelector<HTMLButtonElement>('.close-menu')!.click();
    await fixture.whenStable();
    expect(menu.getAttribute('aria-expanded')).toBe('false');
  });
});
