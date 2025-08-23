// Please see documentation at https://learn.microsoft.com/aspnet/core/client-side/bundling-and-minification
// for details on configuring this project to bundle and minify static web assets.

// Styles CSS pour le scanner
const scannerStyles = `
    #scanner-video {
        border: 2px solid #007bff;
        border-radius: 8px;
    }
    
    .scanner-overlay {
        position: absolute;
        top: 50%;
        left: 50%;
        transform: translate(-50%, -50%);
        width: 200px;
        height: 200px;
        border: 2px solid #ff0000;
        border-radius: 10px;
        pointer-events: none;
    }
    
    .scanner-line {
        position: absolute;
        width: 100%;
        height: 2px;
        background: linear-gradient(to right, transparent, #ff0000, transparent);
        animation: scan 2s linear infinite;
    }
    
    @keyframes scan {
        0% { top: 0; }
        100% { top: 100%; }
    }
`;

// Injecter les styles
const styleSheet = document.createElement("style");
styleSheet.type = "text/css";
styleSheet.innerText = scannerStyles;
document.head.appendChild(styleSheet);
