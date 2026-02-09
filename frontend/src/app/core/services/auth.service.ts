import { HttpClient } from '@angular/common/http';
import { Injectable } from '@angular/core';
import { Router } from '@angular/router';
import { BehaviorSubject, Observable, of } from 'rxjs';
import { catchError, map, tap } from 'rxjs/operators';
import { environment } from '../../../environments/environment';
import { ApiResponse } from '../models/api-response.model';
import { LoginResponse, UserProfile } from '../models/auth.model';

@Injectable({ providedIn: 'root' })
export class AuthService {
  private readonly baseUrl = `${environment.apiBaseUrl}/auth`;
  private readonly tokenStorageKey = 'marcel.access_token';
  private readonly profileStorageKey = 'marcel.profile';

  private readonly profileSubject = new BehaviorSubject<UserProfile | null>(this.readProfileFromStorage());
  readonly profile$ = this.profileSubject.asObservable();

  constructor(
    private readonly http: HttpClient,
    private readonly router: Router
  ) {}

  login(email: string, password: string): Observable<LoginResponse> {
    return this.http
      .post<ApiResponse<LoginResponse>>(`${this.baseUrl}/login`, { email, password })
      .pipe(
        map((response) => this.unwrap(response)),
        tap((payload) => this.persistSession(payload))
      );
  }

  refresh(): Observable<LoginResponse> {
    const token = this.getAccessToken();
    if (!token) {
      return of({ accessToken: '', expiresAtUtc: '', profile: {} as UserProfile });
    }

    return this.http
      .post<ApiResponse<LoginResponse>>(`${this.baseUrl}/refresh`, { accessToken: token })
      .pipe(
        map((response) => this.unwrap(response)),
        tap((payload) => this.persistSession(payload))
      );
  }

  me(): Observable<UserProfile> {
    return this.http.get<ApiResponse<UserProfile>>(`${this.baseUrl}/me`).pipe(map((response) => this.unwrap(response)));
  }

  bootstrapProfile(): Observable<UserProfile | null> {
    if (!this.getAccessToken()) {
      return of(null);
    }

    return this.me().pipe(
      tap((profile) => {
        this.profileSubject.next(profile);
        localStorage.setItem(this.profileStorageKey, JSON.stringify(profile));
      }),
      catchError(() => {
        this.logout(false);
        return of(null);
      })
    );
  }

  getAccessToken(): string | null {
    return localStorage.getItem(this.tokenStorageKey);
  }

  getProfileSnapshot(): UserProfile | null {
    return this.profileSubject.value;
  }

  isAuthenticated(): boolean {
    return !!this.getAccessToken();
  }

  hasRole(role: string): boolean {
    const profile = this.profileSubject.value;
    if (!profile) {
      return false;
    }

    return profile.roles.some((item) => item.toLowerCase() === role.toLowerCase());
  }

  hasAnyRole(roles: string[]): boolean {
    if (!roles.length) {
      return true;
    }

    return roles.some((role) => this.hasRole(role));
  }

  logout(navigate = true): void {
    localStorage.removeItem(this.tokenStorageKey);
    localStorage.removeItem(this.profileStorageKey);
    this.profileSubject.next(null);

    if (navigate) {
      this.router.navigate(['/login']);
    }
  }

  handleUnauthorized(): void {
    this.logout(true);
  }

  private persistSession(payload: LoginResponse): void {
    localStorage.setItem(this.tokenStorageKey, payload.accessToken);
    localStorage.setItem(this.profileStorageKey, JSON.stringify(payload.profile));
    this.profileSubject.next(payload.profile);
  }

  private readProfileFromStorage(): UserProfile | null {
    const raw = localStorage.getItem(this.profileStorageKey);
    if (!raw) {
      return null;
    }

    try {
      return JSON.parse(raw) as UserProfile;
    } catch {
      localStorage.removeItem(this.profileStorageKey);
      return null;
    }
  }

  private unwrap<T>(response: ApiResponse<T>): T {
    if (!response.success) {
      throw new Error(response.errors?.join(', ') || response.message || 'Request failed.');
    }

    return response.data;
  }
}
