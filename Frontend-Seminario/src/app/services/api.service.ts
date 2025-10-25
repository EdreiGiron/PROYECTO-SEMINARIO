import { Injectable } from '@angular/core';
import { HttpClient, HttpParams } from '@angular/common/http';
import { Observable } from 'rxjs';
import { environment } from '../../environments/environment';

@Injectable({ providedIn: 'root' })
export class ApiService {
  constructor(private http: HttpClient) {}

  private buildParams(params?: Record<string, any>) {
    return new HttpParams({ fromObject: (params ?? {}) as any });
  }

  get<T>(url: string, params?: Record<string, any>): Observable<T> {
    return this.http.get<T>(`${environment.apiUrl}${url}`, {
      params: this.buildParams(params),
      observe: 'body',
      responseType: 'json'
    });
  }

  post<T>(url: string, body?: any): Observable<T> {
    return this.http.post<T>(`${environment.apiUrl}${url}`, body, {
      observe: 'body',
      responseType: 'json'
    });
  }

  put<T>(url: string, body?: any): Observable<T> {
    return this.http.put<T>(`${environment.apiUrl}${url}`, body, {
      observe: 'body',
      responseType: 'json'
    });
  }

  patch<T>(url: string, body?: any): Observable<T> {
    return this.http.patch<T>(`${environment.apiUrl}${url}`, body, {
      observe: 'body',
      responseType: 'json'
    });
  }

  delete<T>(url: string): Observable<T> {
    return this.http.delete<T>(`${environment.apiUrl}${url}`, {
      observe: 'body',
      responseType: 'json'
    });
  }
}
