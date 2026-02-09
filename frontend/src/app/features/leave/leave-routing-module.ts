import { NgModule } from '@angular/core';
import { RouterModule, Routes } from '@angular/router';
import { Leave } from './pages/leave/leave';

const routes: Routes = [
  {
    path: '',
    component: Leave
  }
];

@NgModule({
  imports: [RouterModule.forChild(routes)],
  exports: [RouterModule]
})
export class LeaveRoutingModule {}
