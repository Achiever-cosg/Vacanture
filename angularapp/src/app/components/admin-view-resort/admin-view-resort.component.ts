import { Component, OnDestroy, OnInit } from '@angular/core';
import { Resort } from 'src/app/models/resort.model';
import { ResortService } from '../../services/resort.service';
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

  constructor(private resortService: ResortService) {}

  ngOnInit(): void {
    this.resortService.getAllResorts()
      .pipe(takeUntil(this.destroy$))
      .subscribe({
        next: (data) => { this.resorts = data; },
        error: (error) => console.error('Error fetching resorts:', error)
      });
  }

  ngOnDestroy(): void {
    this.destroy$.next();
    this.destroy$.complete();
  }
}
