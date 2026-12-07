import { HttpClient, provideHttpClient, withInterceptors } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { provideRouter, Router } from '@angular/router';
import { firstValueFrom } from 'rxjs';
import { environment } from '../../../environments/environment';
import { AuthService } from './auth';
import { authInterceptor } from './auth.interceptor';

const api = environment.apiUrl;
const user = { id: 'u1', email: 'admin@x.sg', fullName: 'Admin', roles: ['Admin'] };

describe('authInterceptor', () => {
  let http: HttpClient;
  let backend: HttpTestingController;
  let auth: AuthService;

  beforeEach(() => {
    TestBed.configureTestingModule({
      providers: [provideRouter([]), provideHttpClient(withInterceptors([authInterceptor])), provideHttpClientTesting()],
    });
    http = TestBed.inject(HttpClient);
    backend = TestBed.inject(HttpTestingController);
    auth = TestBed.inject(AuthService);
  });

  afterEach(() => backend.verify());

  async function signIn(token = 'token-1') {
    const done = auth.login('admin@x.sg', 'pw');
    backend.expectOne(`${api}/auth/login`).flush({ accessToken: token, expiresAtUtc: '', user });
    await done;
  }

  it('adds the bearer token to admin requests only', async () => {
    await signIn();

    http.get(`${api}/admin/orders`).subscribe();
    http.get(`${api}/menu`).subscribe();

    expect(backend.expectOne(`${api}/admin/orders`).request.headers.get('Authorization')).toBe('Bearer token-1');
    expect(backend.expectOne(`${api}/menu`).request.headers.has('Authorization')).toBe(false);
  });

  it('refreshes once on 401 and retries with the new token', async () => {
    await signIn('old');

    const result = firstValueFrom(http.get<{ ok: boolean }>(`${api}/admin/orders`));
    backend.expectOne(`${api}/admin/orders`).flush(null, { status: 401, statusText: 'Unauthorized' });
    await Promise.resolve();
    backend.expectOne(`${api}/auth/refresh`).flush({ accessToken: 'new', expiresAtUtc: '', user });
    await new Promise((r) => setTimeout(r));
    const retry = backend.expectOne(`${api}/admin/orders`);
    expect(retry.request.headers.get('Authorization')).toBe('Bearer new');
    retry.flush({ ok: true });

    expect(await result).toEqual({ ok: true });
  });

  it('sends the user to sign in when refresh fails', async () => {
    await signIn();
    const navigate = vi.spyOn(TestBed.inject(Router), 'navigate').mockResolvedValue(true);

    const result = firstValueFrom(http.get(`${api}/admin/orders`)).catch((e) => e);
    backend.expectOne(`${api}/admin/orders`).flush(null, { status: 401, statusText: 'Unauthorized' });
    await Promise.resolve();
    backend.expectOne(`${api}/auth/refresh`).flush(null, { status: 401, statusText: 'Unauthorized' });

    expect((await result).status).toBe(401);
    expect(auth.user()).toBeNull();
    expect(navigate).toHaveBeenCalledWith(['/admin/login'], expect.objectContaining({ queryParams: expect.objectContaining({ expired: 1 }) }));
  });
});
