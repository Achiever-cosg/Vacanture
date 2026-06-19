import { Component, OnDestroy, OnInit } from '@angular/core';
import { ResortService } from '../../services/resort.service';
import { Resort } from 'src/app/models/resort.model';
import { ToastService } from 'src/app/services/toast.service';
import { Subject } from 'rxjs';
import { takeUntil } from 'rxjs/operators';

@Component({
  selector: 'app-customer-view-resort',
  templateUrl: './customer-view-resort.component.html',
  styleUrls: ['./customer-view-resort.component.css']
})
export class CustomerViewResortComponent implements OnInit, OnDestroy {
  resorts: Resort[] = [];
  private destroy$ = new Subject<void>();

  constructor(
    private resortService: ResortService,
    private toast: ToastService
  ) {}

  ngOnInit(): void {
    this.resortService.getAllResorts()
      .pipe(takeUntil(this.destroy$))
      .subscribe({
        next: (resorts) => { this.resorts = resorts; },
        error: (err) => this.toast.httpError(err)
      });
  }

  ngOnDestroy(): void {
    this.destroy$.next();
    this.destroy$.complete();
  }
}
