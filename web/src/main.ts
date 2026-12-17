import { registerLocaleData } from '@angular/common';
import localeHr from '@angular/common/locales/hr';
import { bootstrapApplication } from '@angular/platform-browser';
import { App } from './app/app';
import { appConfig } from './app/app.config';

registerLocaleData(localeHr);

bootstrapApplication(App, appConfig).catch((err) => console.error(err));
