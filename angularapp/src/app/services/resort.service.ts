import { Injectable } from '@angular/core';
import { HttpClient } from '@angular/common/http';
import { Observable } from 'rxjs';
import { Resort } from '../models/resort.model';
import { environment } from '../../environments/environment';

@Injectable({
  providedIn: 'root'
})
export class ResortService {
  private readonly apiUrl: string = environment.apiUrl;

  constructor(private http: HttpClient) {}

  addResort(resort: Resort): Observable<Resort> {
    return this.http.post<Resort>(`${this.apiUrl}/api/resort`, resort);
  }

  getAllResorts(): Observable<Resort[]> {
    return this.http.get<Resort[]>(`${this.apiUrl}/api/resort`);
  }

  getResortById(resortId: number): Observable<Resort> {
    return this.http.get<Resort>(`${this.apiUrl}/api/resort/${resortId}`);
  }

  updateResort(id: number, resortDetails: Resort): Observable<Resort> {
    return this.http.put<Resort>(`${this.apiUrl}/api/resort/${id}`, resortDetails);
  }

  deleteResort(resortId: number): Observable<void> {
    return this.http.delete<void>(`${this.apiUrl}/api/resort/${resortId}`);
  }
}
