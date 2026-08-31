import { Component, OnDestroy } from '@angular/core';
import { NgForm } from '@angular/forms';
import { Router } from '@angular/router';
import { Resort } from 'src/app/models/resort.model';
import { ResortService } from 'src/app/services/resort.service';
import { ToastService } from 'src/app/services/toast.service';
import { Subject } from 'rxjs';
import { takeUntil } from 'rxjs/operators';

@Component({
  selector: 'app-add-resort',
  templateUrl: './add-resort.component.html',
  styleUrls: ['./add-resort.component.css']
})
export class AddResortComponent implements OnDestroy {
  newResort: Resort = {
    ResortName: '',
    ResortImageUrl: '',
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
    private toast: ToastService
  ) {}

  addNewResort(form: NgForm): void {
    if (form.invalid) { return; }
    this.isLoading = true;
    this.resortService.addResort(this.newResort)
      .pipe(takeUntil(this.destroy$))
      .subscribe({
        next: () => {
          this.isLoading = false;
          this.toast.success('Resort added', `"${this.newResort.ResortName}" has been created successfully.`);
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
