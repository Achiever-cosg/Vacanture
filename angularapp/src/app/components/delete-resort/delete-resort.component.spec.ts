import { ComponentFixture, TestBed } from '@angular/core/testing';
import { RouterTestingModule } from '@angular/router/testing';
import { HttpClientTestingModule } from '@angular/common/http/testing';
import { FormsModule } from '@angular/forms';
import { ActivatedRoute } from '@angular/router';
import { of } from 'rxjs';
import { DeleteResortComponent } from './delete-resort.component';

describe('DeleteResortComponent', () => {
  let component: DeleteResortComponent;
  let fixture: ComponentFixture<DeleteResortComponent>;

  beforeEach(async () => {
    await TestBed.configureTestingModule({
      declarations: [DeleteResortComponent],
      imports: [RouterTestingModule, HttpClientTestingModule, FormsModule],
      providers: [
        { provide: ActivatedRoute, useValue: { params: of({ id: '1' }) } }
      ]
    }).compileComponents();
  });

  beforeEach(() => {
    fixture = TestBed.createComponent(DeleteResortComponent);
    component = fixture.componentInstance;
    fixture.detectChanges();
  });

  it('should create', () => {
    expect(component).toBeTruthy();
  });

  it('should contain Delete Resort heading', () => {
    const html = fixture.debugElement.nativeElement.outerHTML;
    expect(html).toContain('Delete Resort');
  });
});
