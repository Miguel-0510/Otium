(function () {
    function temaGuardado() {
        try { return localStorage.getItem('otium-tema'); } catch (e) { return null; }
    }
    function varianteGuardada() {
        try { return localStorage.getItem('otium-tema-variante'); } catch (e) { return null; }
    }
    function aplicar(tema, variante) {
        document.documentElement.setAttribute('data-theme', tema);
        if (tema === 'dark' && variante) {
            document.documentElement.setAttribute('data-theme-variant', variante);
        } else {
            document.documentElement.removeAttribute('data-theme-variant');
        }
        var meta = document.getElementById('meta-color-tema');
        if (meta) {
            meta.setAttribute('content', tema === 'dark' ? '#171512' : '#F3EAD7');
        }
    }
    function aplicarGuardadoOPreferido() {
        // Respetar el tema ya renderizado por el servidor (data-theme) para evitar parpadeo
        var actual = document.documentElement.getAttribute('data-theme');
        var guardado = temaGuardado();
        
        // Si localStorage difiere del renderizado, sincronizar localStorage con el renderizado
        // (el servidor ya leyó localStorage al renderizar, así que debería coincidir)
        var preferido = actual || guardado || (window.matchMedia('(prefers-color-scheme: dark)').matches ? 'dark' : 'light');
        
        // Asegurar que localStorage coincida con lo renderizado
        if (guardado !== preferido) {
            try { localStorage.setItem('otium-tema', preferido); } catch (e) { }
        }
        
        var variante = varianteGuardada() || 'classica';
        aplicar(preferido, preferido === 'dark' ? variante : null);
    }
    aplicarGuardadoOPreferido();

    window.otiumTema = {
        obtener: function () {
            return document.documentElement.getAttribute('data-theme') || 'light';
        },
        obtenerVariante: function () {
            return document.documentElement.getAttribute('data-theme-variant') || 'classica';
        },
        alternar: async function () {
            var actual = document.documentElement.getAttribute('data-theme') || 'light';
            var nuevo = actual === 'dark' ? 'light' : 'dark';
            var r = document.querySelector('.boton-tema').getBoundingClientRect();
            try { localStorage.setItem('otium-tema', nuevo); } catch (e) { }
            await window.otiumWipe(r.left + r.width / 2, r.top + r.height / 2, function () { aplicar(nuevo); });
            return nuevo;
        },
        establecerVariante: function (variante) {
            var tema = document.documentElement.getAttribute('data-theme') || 'light';
            console.log('[otiumTema] establecerVariante called:', variante, 'current theme:', tema);
            if (tema === 'dark') {
                aplicar(tema, variante);
                try { localStorage.setItem('otium-tema-variante', variante); } catch (e) { }
                console.log('[otiumTema] variant applied, data-theme-variant:', document.documentElement.getAttribute('data-theme-variant'));
            }
        }
    };

    document.addEventListener('DOMContentLoaded', function () {
        if (window.Blazor && window.Blazor.addEventListener) {
            window.Blazor.addEventListener('enhancedload', aplicarGuardadoOPreferido);
        }
    });
})();
