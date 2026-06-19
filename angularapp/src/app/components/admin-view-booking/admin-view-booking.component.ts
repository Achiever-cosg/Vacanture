import { Component, OnDestroy, OnInit } from '@angular/core';
import { Booking } from 'src/app/models/booking.model';
import { BookingService } from 'src/app/services/booking.service';
import { ToastService } from 'src/app/services/toast.service';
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

  constructor(
    private bookingService: BookingService,
    private toast: ToastService
  ) {}

  ngOnInit(): void {
    this.getAllBookings();
  }

  getAllBookings(): void {
    this.bookingService.getAllBookings()
      .pipe(takeUntil(this.destroy$))
      .subscribe({
        next: (data) => { this.bookings = data; },
        error: (err) => this.toast.httpError(err)
      });
  }

  accept(bookingId: number): void {
    const booking = this.bookings.find(b => b.BookingId === bookingId);
    if (!booking) { return; }
    this.bookingService.updateBookingStatus(bookingId, 'Accepted')
      .pipe(takeUntil(this.destroy$))
      .subscribe({
        next: () => {
          booking.Status = 'Accepted';
          this.toast.success('Booking accepted', `Booking #${bookingId} has been approved.`);
        },
        error: (err) => this.toast.httpError(err)
      });
  }

  reject(bookingId: number): void {
    const booking = this.bookings.find(b => b.BookingId === bookingId);
    if (!booking) { return; }
    this.bookingService.updateBookingStatus(bookingId, 'Rejected')
      .pipe(takeUntil(this.destroy$))
      .subscribe({
        next: () => {
          booking.Status = 'Rejected';
          this.toast.warning('Booking rejected', `Booking #${bookingId} has been declined.`);
        },
        error: (err) => this.toast.httpError(err)
      });
  }

  ngOnDestroy(): void {
    this.destroy$.next();
    this.destroy$.complete();
  }
}
