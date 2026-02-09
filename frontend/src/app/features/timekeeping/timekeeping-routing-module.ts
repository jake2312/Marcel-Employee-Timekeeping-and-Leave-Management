import { NgModule } from '@angular/core';
import { RouterModule, Routes } from '@angular/router';
import { Timekeeping } from './pages/timekeeping/timekeeping';

const routes: Routes = [
  {
    path: '',
    component: Timekeeping
  }
];

@NgModule({
  imports: [RouterModule.forChild(routes)],
  exports: [RouterModule]
})
export class TimekeepingRoutingModule {}
