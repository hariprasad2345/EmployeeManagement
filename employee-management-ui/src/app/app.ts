import { Component, OnInit, inject } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { Employee } from './employee.model';
import { EmployeeService } from './employee.service';

@Component({
  selector: 'app-root',
  imports: [CommonModule, ReactiveFormsModule],
  templateUrl: './app.html',
  styleUrl: './app.scss'
})
export class App implements OnInit {
  private readonly fb = inject(FormBuilder);
  private readonly employeeService = inject(EmployeeService);

  employees: Employee[] = [];
  errorMessage = '';
  selectedEmployeeId: number | null = null;

  employeeForm = this.fb.nonNullable.group({
    firstName: ['', [Validators.required]],
    lastName: ['', [Validators.required]],
    email: ['', [Validators.required, Validators.email]],
    department: ['', [Validators.required]],
    dateOfJoining: ['', [Validators.required]],
    salary: [0, [Validators.required, Validators.min(1)]]
  });

  ngOnInit(): void {
    this.loadEmployees();
  }

  submit(): void {
    if (this.employeeForm.invalid) {
      this.employeeForm.markAllAsTouched();
      return;
    }

    const formValue = this.employeeForm.getRawValue();
    const payload: Employee = {
      ...formValue,
      salary: Number(formValue.salary)
    };

    if (this.selectedEmployeeId === null) {
      this.employeeService.addEmployee(payload).subscribe({
        next: () => {
          this.resetForm();
          this.loadEmployees();
        },
        error: () => (this.errorMessage = 'Could not add employee.')
      });
      return;
    }

    this.employeeService.updateEmployee(this.selectedEmployeeId, payload).subscribe({
      next: () => {
        this.resetForm();
        this.loadEmployees();
      },
      error: () => (this.errorMessage = 'Could not update employee.')
    });
  }

  edit(employee: Employee): void {
    if (!employee.id) {
      return;
    }

    this.selectedEmployeeId = employee.id;
    this.employeeForm.setValue({
      firstName: employee.firstName,
      lastName: employee.lastName,
      email: employee.email,
      department: employee.department,
      dateOfJoining: employee.dateOfJoining,
      salary: employee.salary
    });
  }

  remove(id?: number): void {
    if (!id) {
      return;
    }

    this.employeeService.deleteEmployee(id).subscribe({
      next: () => this.loadEmployees(),
      error: () => (this.errorMessage = 'Could not delete employee.')
    });
  }

  cancelEdit(): void {
    this.resetForm();
  }

  private loadEmployees(): void {
    this.employeeService.getEmployees().subscribe({
      next: (employees) => {
        this.errorMessage = '';
        this.employees = employees;
      },
      error: () => (this.errorMessage = 'Could not load employees. Start the API first.')
    });
  }

  private resetForm(): void {
    this.selectedEmployeeId = null;
    this.employeeForm.reset({
      firstName: '',
      lastName: '',
      email: '',
      department: '',
      dateOfJoining: '',
      salary: 0
    });
  }
}
