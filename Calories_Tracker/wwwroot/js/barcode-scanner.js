// Scanner de codes-barres utilisant QuaggaJS
class BarcodeScanner {
    constructor() {
        this.isScanning = false;
        this.modal = null;
        this.video = null;
        this.init();
    }

    init() {
        this.modal = document.getElementById('scannerModal');
        this.video = document.getElementById('scanner-video');
        
        // �v�nement pour d�marrer le scan
        document.getElementById('startScanBtn').addEventListener('click', () => {
            this.startScanning();
        });

        // �v�nement pour arr�ter le scan quand la modal se ferme
        this.modal.addEventListener('hidden.bs.modal', () => {
            this.stopScanning();
        });
    }

    async startScanning() {
        try {
            // Vérifier si la caméra est disponible
            if (!navigator.mediaDevices || !navigator.mediaDevices.getUserMedia) {
                this.showError('La caméra n\'est pas disponible sur cet appareil.');
                return;
            }

            // Vérifier si on est en HTTPS ou localhost pour l'accès caméra
            const isSecureContext = window.isSecureContext || location.hostname === 'localhost' || location.hostname === '127.0.0.1';
            if (!isSecureContext) {
                this.showError('L\'accès à la caméra nécessite une connexion sécurisée (HTTPS). Veuillez utiliser https:// dans l\'URL.');
                return;
            }

            // Ouvrir la modal
            const modalInstance = new bootstrap.Modal(this.modal);
            modalInstance.show();

            // Tester l'accès à la caméra d'abord
            try {
                const stream = await navigator.mediaDevices.getUserMedia({ 
                    video: { 
                        facingMode: "environment",
                        width: { ideal: 640 },
                        height: { ideal: 480 }
                    } 
                });
                // Arrêter le stream de test
                stream.getTracks().forEach(track => track.stop());
            } catch (cameraError) {
                console.error('Erreur d\'accès caméra:', cameraError);
                this.showError('Impossible d\'accéder à la caméra: ' + cameraError.message + '. Vérifiez les permissions.');
                return;
            }

            // D�marrer QuaggaJS
            Quagga.init({
                inputStream: {
                    name: "Live",
                    type: "LiveStream",
                    target: this.video,
                    constraints: {
                        width: 640,
                        height: 480,
                        facingMode: "environment" // Cam�ra arri�re sur mobile
                    }
                },
                locator: {
                    patchSize: "medium",
                    halfSample: true
                },
                numOfWorkers: 2,
                decoder: {
                    readers: [
                        "code_128_reader",
                        "ean_reader",
                        "ean_8_reader",
                        "code_39_reader",
                        "code_39_vin_reader",
                        "codabar_reader",
                        "upc_reader",
                        "upc_e_reader",
                        "i2of5_reader"
                    ]
                },
                locate: true
            }, (err) => {
                if (err) {
                    console.error('Erreur lors de l\'initialisation de QuaggaJS:', err);
                    this.showError('Erreur lors de l\'acc�s � la cam�ra: ' + err.message);
                    return;
                }
                
                console.log("Scanner initialis�");
                this.isScanning = true;
                Quagga.start();
            });

            // �couter les d�tections de codes-barres
            Quagga.onDetected((data) => {
                const code = data.codeResult.code;
                console.log('Code-barres d�tect�:', code);
                
                // V�rifier la qualit� de la d�tection
                if (data.codeResult.startInfo.error < 0.1) {
                    this.onBarcodeDetected(code);
                }
            });

        } catch (error) {
            console.error('Erreur:', error);
            this.showError('Erreur lors du d�marrage du scanner: ' + error.message);
        }
    }

    stopScanning() {
        if (this.isScanning) {
            Quagga.stop();
            this.isScanning = false;
            console.log("Scanner arr�t�");
        }
        
        // Nettoyer l'affichage
        this.clearError();
        document.getElementById('scanner-result').innerHTML = '';
    }

    onBarcodeDetected(code) {
        // Afficher le code détecté
        document.getElementById('scanner-result').innerHTML = 
            `<div class="alert alert-success">Code détecté: <strong>${code}</strong><br>Recherche du produit...</div>`;
        
        // Insérer le code dans le champ de saisie
        document.getElementById('BarcodeValue').value = code;
        
        // Arrêter le scanner et fermer la modal après un court délai
        setTimeout(() => {
            this.stopScanning();
            bootstrap.Modal.getInstance(this.modal).hide();
            
            // Déclencher automatiquement la recherche du produit
            setTimeout(() => {
                // Trouver le formulaire de recherche et le soumettre
                const searchForm = document.querySelector('form[action*="SearchBarcode"]');
                if (searchForm) {
                    searchForm.submit();
                }
            }, 500);
        }, 1500);
    }

    showError(message) {
        const errorDiv = document.getElementById('scanner-error');
        errorDiv.textContent = message;
        errorDiv.style.display = 'block';
    }

    clearError() {
        const errorDiv = document.getElementById('scanner-error');
        errorDiv.style.display = 'none';
    }
}

// Initialiser le scanner quand le DOM est charg�
document.addEventListener('DOMContentLoaded', () => {
    new BarcodeScanner();
});