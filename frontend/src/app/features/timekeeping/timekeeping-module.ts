import { NgModule } from '@angular/core';
import { CommonModule } from '@angular/common';
import { TimekeepingRoutingModule } from './timekeeping-routing-module';
import { Timekeeping } from './pages/timekeeping/timekeeping';
import { SharedModule } from '../../shared/shared-module';

@NgModule({
  declarations: [Timekeeping],
  imports: [CommonModule, SharedModule, TimekeepingRoutingModule]
})
export class TimekeepingModule {}
