import { Component, OnDestroy, OnInit } from '@angular/core';
import { ActivatedRoute, Router } from '@angular/router';
import { Resort } from 'src/app/models/resort.model';
import { ResortService } from 'src/app/services/resort.service';
import { ToastService } from 'src/app/services/toast.service';
import { Subject } from 'rxjs';
import { takeUntil } from 'rxjs/operators';

@Component({
  selector: 'app-delete-resort',
  templateUrl: './delete-resort.component.html',
  styleUrls: ['./delete-resort.component.css']
})
export class DeleteResortComponent implements OnInit, OnDestroy {
  resortId: number;
  resortDetails: Resort = {
    ResortName: '',
    ResortLocation: '',
    ResortAvailableStatus: '',
    Price: 0,
    Capacity: 0,
    Description: ''
  };
  isLoading = false;
  private destroy$ = new Subject<void>();

  constructor(
    private resortService: ResortService,
    private router: Router,
    private route: ActivatedRoute,
    private toast: ToastService
  ) {}

  ngOnInit(): void {
    this.route.params
      .pipe(takeUntil(this.destroy$))
      .subscribe({
        next: (params) => {
          this.resortId = +params['id'];
          this.resortService.getResortById(this.resortId)
            .pipe(takeUntil(this.destroy$))
            .subscribe({
              next: (data: Resort) => { this.resortDetails = data; },
              error: (err) => this.toast.httpError(err)
            });
        }
      });
  }

  deleteResort(): void {
    this.isLoading = true;
    this.resortService.deleteResort(this.resortId)
      .pipe(takeUntil(this.destroy$))
      .subscribe({
        next: () => {
          this.isLoading = false;
          this.toast.success('Resort deleted', `"${this.resortDetails.ResortName}" has been removed.`);
          this.router.navigate(['/admin-view-resort']);
        },
        error: (err) => {
          this.isLoading = false;
          this.toast.httpError(err);
        }
      });
  }

  cancel(): void {
    this.router.navigate(['/admin-view-resort']);
  }

  ngOnDestroy(): void {
    this.destroy$.next();
    this.destroy$.complete();
  }
}
