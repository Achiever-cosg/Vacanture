import { ComponentFixture, TestBed } from '@angular/core/testing';
import { RouterTestingModule } from '@angular/router/testing';
import { HttpClientTestingModule } from '@angular/common/http/testing';
import { FormsModule } from '@angular/forms';
import { ActivatedRoute } from '@angular/router';
import { of } from 'rxjs';
import { EditResortComponent } from './edit-resort.component';

describe('EditResortComponent', () => {
  let component: EditResortComponent;
  let fixture: ComponentFixture<EditResortComponent>;

  beforeEach(async () => {
    await TestBed.configureTestingModule({
      declarations: [EditResortComponent],
      imports: [RouterTestingModule, HttpClientTestingModule, FormsModule],
      providers: [
        { provide: ActivatedRoute, useValue: { params: of({ id: '1' }) } }
      ]
    }).compileComponents();
  });

  beforeEach(() => {
    fixture = TestBed.createComponent(EditResortComponent);
    component = fixture.componentInstance;
    fixture.detectChanges();
  });

  it('should create', () => {
    expect(component).toBeTruthy();
  });

  it('should contain Edit Resort heading', () => {
    const html = fixture.debugElement.nativeElement.outerHTML;
    expect(html).toContain('Edit Resort');
  });
});
