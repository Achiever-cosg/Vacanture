import { Injectable } from '@angular/core';
import { HttpClient } from '@angular/common/http';
import { Observable } from 'rxjs';
import { Resort } from '../models/resort.model';
import { environment } from '../../environments/environment';

const API_V1 = '/api/v1';

@Injectable({
  providedIn: 'root'
})
export class ResortService {
  private readonly base: string = environment.apiUrl + API_V1;

  constructor(private http: HttpClient) {}

  // POST /api/v1/Resorts
  addResort(resort: Resort): Observable<Resort> {
    return this.http.post<Resort>(`${this.base}/Resorts`, resort);
  }

  // GET /api/v1/Resorts
  getAllResorts(): Observable<Resort[]> {
    return this.http.get<Resort[]>(`${this.base}/Resorts`);
  }

  // GET /api/v1/Resorts/{id}
  getResortById(resortId: number): Observable<Resort> {
    return this.http.get<Resort>(`${this.base}/Resorts/${resortId}`);
  }

  // PUT /api/v1/Resorts/{id}
  updateResort(id: number, resortDetails: Resort): Observable<void> {
    return this.http.put<void>(`${this.base}/Resorts/${id}`, resortDetails);
  }

  // DELETE /api/v1/Resorts/{id}
  deleteResort(resortId: number): Observable<void> {
    return this.http.delete<void>(`${this.base}/Resorts/${resortId}`);
  }
}
