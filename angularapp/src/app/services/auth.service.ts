import { Injectable } from '@angular/core';
import { HttpClient } from '@angular/common/http';
import { Observable, throwError } from 'rxjs';
import { catchError, map } from 'rxjs/operators';
import { User } from '../models/user.model';
import { jwtDecode } from 'jwt-decode';
import { environment } from '../../environments/environment';

const TOKEN_KEY = 'accessToken';

@Injectable({
  providedIn: 'root'
})
export class AuthService {
  private readonly apiUrl: string = environment.apiUrl;

  constructor(private http: HttpClient) {}

  login(email: string, password: string): Observable<{ token: string }> {
    return this.http.post<{ token: string }>(`${this.apiUrl}/api/login`, { email, password })
      .pipe(
        map(response => {
          if (response.token) {
            this.storeToken(response.token);
          }
          return response;
        }),
        catchError(this.handleError)
      );
  }

  register(user: User): Observable<User> {
    return this.http.post<User>(`${this.apiUrl}/api/register`, user)
      .pipe(catchError(this.handleError));
  }

  logout(): void {
    localStorage.removeItem(TOKEN_KEY);
  }

  isLoggedIn(): boolean {
    const token = this.getToken();
    if (!token) { return false; }
    try {
      const decoded: { exp?: number } = jwtDecode(token);
      if (decoded.exp && decoded.exp * 1000 < Date.now()) {
        // Token has expired — clean up and report as logged out
        this.logout();
        return false;
      }
      return true;
    } catch {
      this.logout();
      return false;
    }
  }

  storeToken(token: string): void {
    localStorage.setItem(TOKEN_KEY, token);
  }

  getToken(): string | null {
    return localStorage.getItem(TOKEN_KEY);
  }

  decodeToken(): Record<string, unknown> | null {
    const token = this.getToken();
    if (!token) { return null; }
    try {
      return jwtDecode<Record<string, unknown>>(token);
    } catch {
      return null;
    }
  }

  getUserRole(): string {
    const decoded = this.decodeToken();
    if (!decoded) { return ''; }
    return (decoded['http://schemas.microsoft.com/ws/2008/06/identity/claims/role'] as string) || '';
  }

  isAuthorized(allowedRoles: string[]): boolean {
    return allowedRoles.includes(this.getUserRole());
  }

  getUserById(userId: number): Observable<User> {
    return this.http.get<User>(`${this.apiUrl}/api/${userId}`)
      .pipe(catchError(this.handleError));
  }

  private handleError(error: { error: ErrorEvent; status: number; message: string }) {
    let errorMessage = 'An error occurred';
    if (error.error instanceof ErrorEvent) {
      errorMessage = `Error: ${error.error.message}`;
    } else {
      errorMessage = `Error Code: ${error.status}\nMessage: ${error.message}`;
    }
    console.error(errorMessage);
    return throwError(() => new Error(errorMessage));
  }
}
