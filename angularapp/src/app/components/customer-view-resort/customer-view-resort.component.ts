import { Component, OnDestroy, OnInit } from '@angular/core';
import { ResortService } from '../../services/resort.service';
import { Resort } from 'src/app/models/resort.model';
import { Subject } from 'rxjs';
import { takeUntil } from 'rxjs/operators';

@Component({
  selector: 'app-customer-view-resort',
  templateUrl: './customer-view-resort.component.html',
  styleUrls: ['./customer-view-resort.component.css']
})
export class CustomerViewResortComponent implements OnInit, OnDestroy {
  resorts: Resort[] = [];
  errorMessage = '';
  private destroy$ = new Subject<void>();

  constructor(private resortService: ResortService) {}

  ngOnInit(): void {
    this.getAllResorts();
  }

  getAllResorts(): void {
    this.resortService.getAllResorts()
      .pipe(takeUntil(this.destroy$))
      .subscribe({
        next: (resorts) => {
          this.resorts = resorts;
        },
        error: (error) => {
          console.error('Error fetching resorts:', error);
          this.errorMessage = 'Failed to load resorts. Please try again.';
        }
      });
  }

  ngOnDestroy(): void {
    this.destroy$.next();
    this.destroy$.complete();
  }
}
