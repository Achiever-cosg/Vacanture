import { Injectable } from '@angular/core';
import { HttpClient } from '@angular/common/http';
import { Observable } from 'rxjs';
import { Booking } from '../models/booking.model';
import { environment } from '../../environments/environment';

@Injectable({
  providedIn: 'root'
})
export class BookingService {
  private readonly apiUrl: string = environment.apiUrl;

  constructor(private http: HttpClient) {}

  addBooking(booking: Booking): Observable<Booking> {
    return this.http.post<Booking>(`${this.apiUrl}/api/booking`, booking);
  }

  getAllBookings(): Observable<Booking[]> {
    return this.http.get<Booking[]>(`${this.apiUrl}/api/booking`);
  }

  getBookingsByUserId(userId: number): Observable<Booking | Booking[]> {
    return this.http.get<Booking | Booking[]>(`${this.apiUrl}/api/booking/${userId}`);
  }

  updateBooking(booking: Booking, bookingId: number): Observable<Booking> {
    return this.http.put<Booking>(`${this.apiUrl}/api/booking/${bookingId}`, booking);
  }

  deleteBooking(bookingId: number): Observable<void> {
    return this.http.delete<void>(`${this.apiUrl}/api/booking/${bookingId}`);
  }
}
