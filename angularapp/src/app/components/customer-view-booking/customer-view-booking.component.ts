import { Component, OnDestroy, OnInit } from '@angular/core';
import { Router } from '@angular/router';
import { Booking } from 'src/app/models/booking.model';
import { BookingService } from 'src/app/services/booking.service';
import { AuthService } from 'src/app/services/auth.service';
import { ToastService } from 'src/app/services/toast.service';
import { Subject } from 'rxjs';
import { takeUntil } from 'rxjs/operators';

@Component({
  selector: 'app-customer-view-booking',
  templateUrl: './customer-view-booking.component.html',
  styleUrls: ['./customer-view-booking.component.css']
})
export class CustomerViewBookingComponent implements OnInit, OnDestroy {
  bookings: Booking[] = [];
  private destroy$ = new Subject<void>();

  constructor(
    private bookingService: BookingService,
    private authService: AuthService,
    private router: Router,
    private toast: ToastService
  ) {}

  ngOnInit(): void {
    this.getMyBookings();
  }

  getMyBookings(): void {
    const decoded = this.authService.decodeToken();
    if (!decoded) { return; }
    const userId: number = decoded['http://schemas.xmlsoap.org/ws/2005/05/identity/claims/nameidentifier'] as number;
    this.bookingService.getBookingsByUserId(userId)
      .pipe(takeUntil(this.destroy$))
      .subscribe({
        next: (data) => { this.bookings = data; },
        error: (err) => this.toast.httpError(err)
      });
  }

  deleteBooking(bookingId: number): void {
    this.router.navigate(['/deletebooking', bookingId]);
  }

  ngOnDestroy(): void {
    this.destroy$.next();
    this.destroy$.complete();
  }
}
