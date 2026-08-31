import { Component, OnDestroy, OnInit } from '@angular/core';
import { NgForm } from '@angular/forms';
import { ActivatedRoute, Router } from '@angular/router';
import { Resort } from 'src/app/models/resort.model';
import { ResortService } from 'src/app/services/resort.service';
import { ToastService } from 'src/app/services/toast.service';
import { Subject } from 'rxjs';
import { takeUntil } from 'rxjs/operators';

@Component({
  selector: 'app-edit-resort',
  templateUrl: './edit-resort.component.html',
  styleUrls: ['./edit-resort.component.css']
})
export class EditResortComponent implements OnInit, OnDestroy {
  resortDetails: Resort = {
    ResortName: '',
    ResortLocation: '',
    ResortAvailableStatus: '',
    Price: 0,
    Capacity: 0,
    Description: ''
  };
  id: number;
  isLoading = false;
  private destroy$ = new Subject<void>();

  constructor(
    private resortService: ResortService,
    private route: ActivatedRoute,
    private router: Router,
    private toast: ToastService
  ) {}

  ngOnInit(): void {
    this.route.params
      .pipe(takeUntil(this.destroy$))
      .subscribe({
        next: (params) => {
          this.id = +params['id'];
          this.resortService.getResortById(this.id)
            .pipe(takeUntil(this.destroy$))
            .subscribe({
              next: (data: Resort) => { this.resortDetails = data; },
              error: (err) => this.toast.httpError(err)
            });
        }
      });
  }

  updateResort(form: NgForm): void {
    if (form.invalid) { return; }
    this.isLoading = true;
    this.resortService.updateResort(this.id, this.resortDetails)
      .pipe(takeUntil(this.destroy$))
      .subscribe({
        next: () => {
          this.isLoading = false;
          this.toast.success('Resort updated', 'Changes have been saved successfully.');
          this.router.navigate(['/admin-view-resort']);
        },
        error: (err) => {
          this.isLoading = false;
          this.toast.httpError(err);
        }
      });
  }

  ngOnDestroy(): void {
    this.destroy$.next();
    this.destroy$.complete();
  }
}
