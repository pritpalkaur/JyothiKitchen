import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { App } from './app';
import { StorefrontLayout } from './layout/storefront-layout';

describe('App', () => {
  beforeEach(async () => {
    await TestBed.configureTestingModule({
      imports: [App, StorefrontLayout],
      providers: [provideRouter([]), provideHttpClient(), provideHttpClientTesting()],
    }).compileComponents();
  });

  it('should create the app', () => {
    const fixture = TestBed.createComponent(App);
    expect(fixture.componentInstance).toBeTruthy();
  });

  it('storefront layout renders the brand name in the header', async () => {
    const fixture = TestBed.createComponent(StorefrontLayout);
    fixture.detectChanges();
    // The footer loads store info; answer it so the layout can settle.
    TestBed.inject(HttpTestingController).match((r) => r.url.endsWith('/store')).forEach((r) => r.flush(null));
    await fixture.whenStable();
    const compiled = fixture.nativeElement as HTMLElement;
    expect(compiled.querySelector('header')?.textContent).toContain('Jyothi');
  });
});
