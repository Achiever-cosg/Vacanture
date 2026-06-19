import { Injectable } from '@angular/core';
import { HttpClient } from '@angular/common/http';
import { Observable } from 'rxjs';
import { Booking } from '../models/booking.model';
import { environment } from '../../environments/environment';

const API_V1 = '/api/v1';

@Injectable({
  providedIn: 'root'
})
export class BookingService {
  private readonly base: string = environment.apiUrl + API_V1;

  constructor(private http: HttpClient) {}

  // POST /api/v1/Bookings
  addBooking(booking: Booking): Observable<Booking> {
    return this.http.post<Booking>(`${this.base}/Bookings`, booking);
  }

  // GET /api/v1/Bookings
  getAllBookings(): Observable<Booking[]> {
    return this.http.get<Booking[]>(`${this.base}/Bookings`);
  }

  // GET /api/v1/Bookings/{bookingId}
  getBookingById(bookingId: number): Observable<Booking> {
    return this.http.get<Booking>(`${this.base}/Bookings/${bookingId}`);
  }

  // GET /api/v1/Users/{userId}/bookings  — user-scoped collection on UsersController
  getBookingsByUserId(userId: number): Observable<Booking[]> {
    return this.http.get<Booking[]>(`${this.base}/Users/${userId}/bookings`);
  }

  // PUT /api/v1/Bookings/{bookingId}/status  — status-only transition
  updateBookingStatus(bookingId: number, status: string): Observable<void> {
    return this.http.put<void>(`${this.base}/Bookings/${bookingId}/status`, { Status: status });
  }

  // DELETE /api/v1/Bookings/{bookingId}
  deleteBooking(bookingId: number): Observable<void> {
    return this.http.delete<void>(`${this.base}/Bookings/${bookingId}`);
  }
}
