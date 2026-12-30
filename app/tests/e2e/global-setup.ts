// The component tests load the built module, so build it from the sources as they are now.
import { buildComponent } from '../../scripts/build-web.mjs';

export default async function globalSetup() {
  await buildComponent();
}
