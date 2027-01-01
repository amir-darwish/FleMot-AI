import { HttpClient, provideHttpClient, withInterceptors } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { Component } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { provideRouter, Router } from '@angular/router';
import { firstValueFrom } from 'rxjs';
import { vi } from 'vitest';
import { apiInterceptor } from './api-interceptor';
import { Auth } from './auth';

@Component({ template: '' })
class EmptyPage {}

describe('apiInterceptor', () => {
  const auth = { getToken: vi.fn(), endSession: vi.fn() };
  let http: HttpClient;
  let server: HttpTestingController;

  beforeEach(() => {
    auth.getToken.mockReset().mockResolvedValue('test-token');
    auth.endSession.mockReset().mockResolvedValue(undefined);
    TestBed.configureTestingModule({
      providers: [
        provideHttpClient(withInterceptors([apiInterceptor])),
        provideHttpClientTesting(),
        provideRouter([{ path: 'sign-in', component: EmptyPage }]),
        { provide: Auth, useValue: auth },
      ],
    });
    http = TestBed.inject(HttpClient);
    server = TestBed.inject(HttpTestingController);
  });

  it('sends the token to the API', async () => {
    const response = firstValueFrom(http.get('/api/v1/me'));
    const call = await vi.waitFor(() => server.expectOne('/api/v1/me'));
    expect(call.request.headers.get('Authorization')).toBe('Bearer test-token');
    call.flush({});
    await response;
  });

  it.each(['https://example.com/api/v1/me', '//example.com/api/v1/me', '/apix/me', '/logo.svg'])(
    'never sends the token to %s',
    (url) => {
      http.get(url).subscribe();
      const call = server.expectOne(url);
      expect(call.request.headers.has('Authorization')).toBe(false);
      expect(auth.getToken).not.toHaveBeenCalled();
    },
  );

  it('ends the session and opens the sign-in page after a 401', async () => {
    const response = firstValueFrom(http.get('/api/v1/me'));
    const call = await vi.waitFor(() => server.expectOne('/api/v1/me'));
    call.flush({ code: 'unauthorized' }, { status: 401, statusText: 'Unauthorized' });

    await expect(response).rejects.toMatchObject({ status: 401 });
    expect(auth.endSession).toHaveBeenCalledOnce();
    await vi.waitFor(() => expect(TestBed.inject(Router).url).toBe('/sign-in'));
  });
});
