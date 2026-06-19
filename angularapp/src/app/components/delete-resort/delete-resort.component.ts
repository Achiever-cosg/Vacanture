import { Component, OnDestroy, OnInit } from '@angular/core';
import { ActivatedRoute, Router } from '@angular/router';
import { Resort } from 'src/app/models/resort.model';
import { ResortService } from 'src/app/services/resort.service';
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
  private destroy$ = new Subject<void>();

  constructor(
    private resortService: ResortService,
    private router: Router,
    private route: ActivatedRoute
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
              error: (error) => console.error('Error fetching resort:', error)
            });
        }
      });
  }

  deleteResort(): void {
    this.resortService.deleteResort(this.resortId)
      .pipe(takeUntil(this.destroy$))
      .subscribe({
        next: () => {
          this.router.navigate(['/adminviewresort']);
        },
        error: (error) => console.error('Error deleting resort:', error)
      });
  }

  cancel(): void {
    this.router.navigate(['/adminviewresort']);
  }

  ngOnDestroy(): void {
    this.destroy$.next();
    this.destroy$.complete();
  }
}
