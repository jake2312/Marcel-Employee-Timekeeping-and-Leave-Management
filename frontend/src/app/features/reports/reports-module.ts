import { NgModule } from '@angular/core';
import { CommonModule } from '@angular/common';
import { ReportsRoutingModule } from './reports-routing-module';
import { Reports } from './pages/reports/reports';
import { SharedModule } from '../../shared/shared-module';

@NgModule({
  declarations: [Reports],
  imports: [CommonModule, SharedModule, ReportsRoutingModule]
})
export class ReportsModule {}
