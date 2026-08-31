import { Component, OnDestroy, OnInit } from '@angular/core';
import { BookingService } from 'src/app/services/booking.service';
import { ActivatedRoute, Router } from '@angular/router';
import { Booking } from 'src/app/models/booking.model';
import { Resort } from 'src/app/models/resort.model';
import { ResortService } from 'src/app/services/resort.service';
import { AuthService } from 'src/app/services/auth.service';
import { ToastService } from 'src/app/services/toast.service';
import { Subject } from 'rxjs';
import { takeUntil } from 'rxjs/operators';

@Component({
  selector: 'app-add-booking',
  templateUrl: './add-booking.component.html',
  styleUrls: ['./add-booking.component.css']
})
export class AddBookingComponent implements OnInit, OnDestroy {
  existingResort: Resort = {
    ResortId: 0,
    ResortName: '',
    ResortImageUrl: '',
    ResortLocation: '',
    ResortAvailableStatus: '',
    Price: 0,
    Capacity: 0,
    Description: ''
  };

  newBooking: Booking = {
    NoOfPersons: 0,
    FromDate: undefined,
    ToDate: undefined,
    Status: 'Pending',
    TotalPrice: 0,
    Address: '',
    UserId: 0,
    ResortId: 0
  };

  resortId: number;
  isLoading = false;
  minDate: string;
  private destroy$ = new Subject<void>();

  constructor(
    private bookingService: BookingService,
    private resortService: ResortService,
    private router: Router,
    private route: ActivatedRoute,
    private authService: AuthService,
    private toast: ToastService
  ) {
    const today = new Date();
    this.minDate = today.toISOString().split('T')[0];
  }

  ngOnInit(): void {
    const decoded = this.authService.decodeToken();
    if (decoded) {
      const userIdClaim = decoded['http://schemas.xmlsoap.org/ws/2005/05/identity/claims/nameidentifier'];
      this.newBooking.UserId = userIdClaim ? Number(userIdClaim) : 0;
    }
    this.route.params
      .pipe(takeUntil(this.destroy$))
      .subscribe({
        next: (params) => {
          this.resortId = +params['id'];
          this.resortService.getResortById(this.resortId)
            .pipe(takeUntil(this.destroy$))
            .subscribe({
              next: (data: Resort) => { 
                this.existingResort = data;
                this.calculateTotalPrice();
              },
              error: (err) => this.toast.httpError(err)
            });
        }
      });
  }

  calculateTotalPrice(): void {
    if (this.newBooking.FromDate && this.newBooking.ToDate && 
        this.newBooking.NoOfPersons > 0 && this.existingResort.Price) {
      
      const fromDate = new Date(this.newBooking.FromDate);
      const toDate = new Date(this.newBooking.ToDate);
      
      const timeDiff = toDate.getTime() - fromDate.getTime();
      const nights = Math.ceil(timeDiff / (1000 * 3600 * 24));
      
      if (nights > 0) {
        this.newBooking.TotalPrice = (this.existingResort.Price || 0) * this.newBooking.NoOfPersons * nights;
      } else {
        this.newBooking.TotalPrice = 0;
      }
    } else {
      this.newBooking.TotalPrice = 0;
    }
  }

  getNights(): number {
    if (this.newBooking.FromDate && this.newBooking.ToDate) {
      const fromDate = new Date(this.newBooking.FromDate);
      const toDate = new Date(this.newBooking.ToDate);
      const timeDiff = toDate.getTime() - fromDate.getTime();
      const nights = Math.ceil(timeDiff / (1000 * 3600 * 24));
      return nights > 0 ? nights : 0;
    }
    return 0;
  }

  onDateChange(): void {
    this.calculateTotalPrice();
  }

  onPersonsChange(): void {
    this.calculateTotalPrice();
  }

  openDialog(): void {
    const modal = document.getElementById('paymentModal');
    if (modal) { modal.style.display = 'block'; }
  }

  confirmBooking(): void {
    this.isLoading = true;
    this.newBooking.ResortId = this.resortId;
    this.bookingService.addBooking(this.newBooking)
      .pipe(takeUntil(this.destroy$))
      .subscribe({
        next: (data) => {
          this.isLoading = false;
          this.newBooking = data;
          this.closeDialog();
          const finalModal = document.getElementById('finalpage');
          if (finalModal) { finalModal.style.display = 'block'; }
        },
        error: (err) => {
          this.isLoading = false;
          this.closeDialog();
          this.toast.httpError(err);
        }
      });
  }

  closeDialog(): void {
    const modal = document.getElementById('paymentModal');
    if (modal) { modal.style.display = 'none'; }
  }

  closeAllModals(): void {
    ['paymentModal', 'finalpage'].forEach(id => {
      const el = document.getElementById(id);
      if (el) { el.style.display = 'none'; }
    });
    this.toast.success('Booking confirmed!', 'Your reservation has been saved. See you there!');
    this.router.navigate(['/customer-view-booking']);
  }

  cancel(): void {
    this.router.navigate(['/customer-view-resort']);
  }

  ngOnDestroy(): void {
    this.destroy$.next();
    this.destroy$.complete();
  }
}
