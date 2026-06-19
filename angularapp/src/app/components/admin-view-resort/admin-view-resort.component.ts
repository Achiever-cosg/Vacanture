import { Component, OnDestroy, OnInit } from '@angular/core';
import { Resort } from 'src/app/models/resort.model';
import { ResortService } from '../../services/resort.service';
import { ToastService } from 'src/app/services/toast.service';
import { Subject } from 'rxjs';
import { takeUntil } from 'rxjs/operators';

@Component({
  selector: 'app-admin-view-resort',
  templateUrl: './admin-view-resort.component.html',
  styleUrls: ['./admin-view-resort.component.css']
})
export class AdminViewResortComponent implements OnInit, OnDestroy {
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
        next: (data) => { this.resorts = data; },
        error: (err) => this.toast.httpError(err)
      });
  }

  ngOnDestroy(): void {
    this.destroy$.next();
    this.destroy$.complete();
  }
}
