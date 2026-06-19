import { Component, OnDestroy, OnInit } from '@angular/core';
import { Booking } from 'src/app/models/booking.model';
import { BookingService } from 'src/app/services/booking.service';
import { Subject } from 'rxjs';
import { takeUntil } from 'rxjs/operators';

@Component({
  selector: 'app-admin-view-booking',
  templateUrl: './admin-view-booking.component.html',
  styleUrls: ['./admin-view-booking.component.css']
})
export class AdminViewBookingComponent implements OnInit, OnDestroy {
  bookings: Booking[] = [];
  private destroy$ = new Subject<void>();

  constructor(private bookingService: BookingService) {}

  ngOnInit(): void {
    this.getAllBookings();
  }

  getAllBookings(): void {
    this.bookingService.getAllBookings()
      .pipe(takeUntil(this.destroy$))
      .subscribe({
        next: (data) => { this.bookings = data; },
        error: (error) => console.error('Error fetching bookings:', error)
      });
  }

  accept(bookingId: number): void {
    const booking = this.bookings.find(b => b.BookingId === bookingId);
    if (!booking) { return; }
    const updated: Booking = { ...booking, Status: 'Accepted' };
    this.bookingService.updateBooking(updated, bookingId)
      .pipe(takeUntil(this.destroy$))
      .subscribe({
        next: () => {
          booking.Status = 'Accepted';
        },
        error: (error) => console.error('Error accepting booking:', error)
      });
  }

  reject(bookingId: number): void {
    const booking = this.bookings.find(b => b.BookingId === bookingId);
    if (!booking) { return; }
    const updated: Booking = { ...booking, Status: 'Rejected' };
    this.bookingService.updateBooking(updated, bookingId)
      .pipe(takeUntil(this.destroy$))
      .subscribe({
        next: () => {
          booking.Status = 'Rejected';
        },
        error: (error) => console.error('Error rejecting booking:', error)
      });
  }

  ngOnDestroy(): void {
    this.destroy$.next();
    this.destroy$.complete();
  }
}
