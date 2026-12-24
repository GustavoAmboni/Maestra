import { maestro } from './maestro/index.js';

document.querySelector('#load').addEventListener('click', async () => {
  const output = document.querySelector('#name');
  try {
    const user = await maestro.play('fetch/user/42');
    output.textContent = user.name;
  } catch (error) {
    output.textContent = `${error.code}: ${error.message}`;
  }
});
