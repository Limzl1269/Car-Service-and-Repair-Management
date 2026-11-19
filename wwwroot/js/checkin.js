// QR check-in: reads the E-Pass with the device camera (jsQR) and submits its reference code.
const video = document.getElementById('camera');
const frame = document.querySelector('.scanner .frame');
const status = document.getElementById('scanner-status');
const scanButton = document.getElementById('scan');
const stopButton = document.getElementById('stop');
const form = document.getElementById('checkin-form');
const codeInput = document.getElementById('code');
const canvas = document.createElement('canvas');
const context = canvas.getContext('2d', { willReadFrequently: true });
let stream = null;

function say(text) {
    status.hidden = false;
    status.textContent = text;
}

function stop() {
    stream?.getTracks().forEach(track => track.stop());
    stream = null;
    video.hidden = frame.hidden = stopButton.hidden = true;
    scanButton.hidden = false;
}

function tick() {
    if (!stream) return;
    if (video.readyState === video.HAVE_ENOUGH_DATA) {
        canvas.width = video.videoWidth;
        canvas.height = video.videoHeight;
        context.drawImage(video, 0, 0);
        const found = jsQR(context.getImageData(0, 0, canvas.width, canvas.height).data, canvas.width, canvas.height, { inversionAttempts: 'dontInvert' });
        if (found && /^TAC-[A-Z0-9]{6}$/.test(found.data.trim().toUpperCase())) {
            codeInput.value = found.data.trim().toUpperCase();
            stop();
            say(`Found ${codeInput.value}. Checking in...`);
            form.requestSubmit();
            return;
        }
    }
    requestAnimationFrame(tick);
}

scanButton.addEventListener('click', async () => {
    if (!navigator.mediaDevices?.getUserMedia) return say('This browser cannot open the camera. Type the code instead.');
    try {
        stream = await navigator.mediaDevices.getUserMedia({ video: { facingMode: 'environment' } });
        video.srcObject = stream;
        await video.play();
        video.hidden = frame.hidden = stopButton.hidden = false;
        scanButton.hidden = status.hidden = true;
        requestAnimationFrame(tick);
    } catch {
        stop();
        say('The camera could not start. Allow camera access in the browser, or type the code instead.');
    }
});

stopButton.addEventListener('click', () => { stop(); say('Camera stopped.'); });
window.addEventListener('pagehide', stop);
